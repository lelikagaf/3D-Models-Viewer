using ModelsViewer.Rendering;
using OpenTK.Mathematics;

namespace ModelsViewer;

public partial class MainForm : Form
{
    private MeshRenderer? renderer;
    private Point previous;
    private MouseButtons drag;
    private float yaw, pitch;
    private float zoom = 1;
    private Vector2 pan;
    private bool wireframe, loading;

    public MainForm() => InitializeComponent();

    private void LoadViewer(object? sender, EventArgs e)
    {
        try
        {
            glControl.MakeCurrent();
            renderer = new MeshRenderer();
            renderer.Initialize();
            ResizeView(sender, e);
            var directory = Path.Combine(AppContext.BaseDirectory, "Models");
            selector.DisplayMember = nameof(ModelDefinition.Name);
            selector.Items.AddRange(ModelDefinition.Discover(directory).ToArray());
            selector.Enabled = selector.Items.Count > 0;
            if (!selector.Enabled)
            {
                statusLabel.Text = "Нет моделей. Добавьте OBJ в папку Models и перезапустите программу.";
                return;
            }

            for (int i = 0; i < selector.Items.Count && renderer.ActiveModel is null; i++)
                selector.SelectedIndex = i;
        }
        catch (Exception ex)
        {
            renderer?.Dispose();
            renderer = null;
            selector.Enabled = false;
            statusLabel.Text = "Ошибка запуска";
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SelectorChanged(object? sender, EventArgs e)
    {
        if (renderer is null || loading || selector.SelectedItem is not ModelDefinition model) return;
        loading = true;
        UseWaitCursor = true;
        statusLabel.Text = "Загрузка модели...";
        statusLabel.Refresh();
        try
        {
            glControl.MakeCurrent();
            renderer.SelectModel(model);
            toggleButton.Enabled = resetButton.Enabled = true;
            angleButton.Enabled = angleButton.Visible = model.Kind == ModelKind.Chamber;
            ResetView();
        }
        catch (Exception ex)
        {
            selector.SelectedItem = renderer.ActiveModel;
            MessageBox.Show(this, ex.Message, $"Ошибка загрузки {model.Name}", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = loading = false;
            statusLabel.Text = renderer.ActiveModel is { } active
                ? $"{Path.GetFileName(active.FilePath)}\n\nВершины   {renderer.VertexCount:N0}\nТреугольники   {renderer.TriangleCount:N0}"
                : "Не удалось открыть OBJ";
        }
    }

    private void ToggleWireframe()
    {
        wireframe = !wireframe;
        toggleButton.Text = wireframe ? "Скрыть сетку" : "Показать сетку";
        glControl.Invalidate();
    }

    private void ResetView()
    {
        EndDrag();
        if (renderer is not null) renderer.Pivot = Vector3.Zero;
        (yaw, pitch) = renderer?.ActiveModel?.Kind switch
        {
            ModelKind.Chamber => (-.43f, .16f),
            ModelKind.Prince => (-0.38f, 0.045f),
            ModelKind.Mazda6 or ModelKind.Karoq => (0.755f, 0.286f),
            _ => (0f, 0f)
        };
        zoom = 1;
        pan = Vector2.Zero;
        glControl.Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData != Keys.Home || selector.DroppedDown) return base.ProcessCmdKey(ref msg, keyData);
        ResetView();
        return true;
    }

    private void FocusPoint(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || renderer is null) return;
        EndDrag();
        glControl.MakeCurrent();
        if (renderer.FocusAt(e.Location, yaw, pitch, wireframe, zoom, pan))
            pan = Vector2.Zero;
        glControl.Invalidate();
    }

    private void StartDrag(object? sender, MouseEventArgs e)
    {
        if (e.Button is not (MouseButtons.Left or MouseButtons.Right)) return;
        drag = e.Button;
        previous = e.Location;
        glControl.Capture = true;
        glControl.Cursor = Cursors.SizeAll;
        glControl.Focus();
    }

    private void EndDrag()
    {
        drag = MouseButtons.None;
        glControl.Cursor = Cursors.Default;
        if (glControl.Capture) glControl.Capture = false;
    }

    private Vector2 ScreenPoint(Point point)
    {
        var size = glControl.ClientSize;
        return new Vector2(2f * point.X / Math.Max(1, size.Width) - 1,
            1 - 2f * point.Y / Math.Max(1, size.Height));
    }

    private void DragView(object? sender, MouseEventArgs e)
    {
        if ((e.Button & drag) == 0) return;
        if (drag == MouseButtons.Left)
        {
            yaw = MathF.IEEERemainder(yaw + (e.X - previous.X) * 0.011f, MathF.Tau);
            pitch = Math.Clamp(pitch + (e.Y - previous.Y) * 0.009f, -MathF.PI / 2, MathF.PI / 2);
        }
        else pan += ScreenPoint(e.Location) - ScreenPoint(previous);
        previous = e.Location;
        glControl.Invalidate();
    }

    private void ZoomView(object? sender, MouseEventArgs e)
    {
        var next = Math.Clamp(zoom * MathF.Pow(1.15f, e.Delta / 120f), 0.25f, 16f);
        var cursor = ScreenPoint(e.Location);
        pan = cursor + (pan - cursor) * (next / zoom);
        zoom = next;
        glControl.Invalidate();
    }

    private void PaintView(object? sender, PaintEventArgs e)
    {
        if (renderer is null || !glControl.IsHandleCreated) return;
        glControl.MakeCurrent();
        renderer.Render(yaw, pitch, wireframe, zoom, pan);
        glControl.SwapBuffers();
    }

    private void ResizeView(object? sender, EventArgs e)
    {
        if (renderer is null || glControl.ClientSize.IsEmpty) return;
        glControl.MakeCurrent();
        renderer.Resize(glControl.ClientSize.Width, glControl.ClientSize.Height);
        glControl.Invalidate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel && renderer is not null && glControl.IsHandleCreated)
        {
            glControl.MakeCurrent();
            renderer.Dispose();
            renderer = null;
        }
    }
}
