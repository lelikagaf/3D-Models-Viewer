using WinFormsOpenGLCube.Rendering;

namespace WinFormsOpenGLCube;

public partial class MainForm : Form
{
    private CarMeshRenderer? renderer;
    private Point? previousMousePosition;
    private bool isDragging;
    private float yaw;
    private float pitch;
    private bool showWireframe;
    private bool isChangingVehicle;

    public MainForm()
    {
        InitializeComponent();
    }

    private void MainForm_Load(object? sender, EventArgs e)
    {
        glControl.Invalidate();
    }

    private void GlControl_Load(object? sender, EventArgs e)
    {
        glControl.MakeCurrent();
        renderer = new CarMeshRenderer();
        renderer.Initialize();
        renderer.Resize(glControl.ClientSize.Width, glControl.ClientSize.Height);
        vehicleSelector.Enabled = true;
        toggleButton.Enabled = true;
        UpdateStatusLabel();
        glControl.Invalidate();
    }

    private void VehicleSelector_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (renderer is null || isChangingVehicle)
        {
            return;
        }

        var vehicle = vehicleSelector.SelectedIndex == 1
            ? VehicleKind.Mazda6
            : VehicleKind.Karoq;
        if (renderer.ActiveVehicle == vehicle)
        {
            return;
        }

        isChangingVehicle = true;
        vehicleSelector.Enabled = false;
        toggleButton.Enabled = false;
        UseWaitCursor = true;
        statusLabel.Text = $"Загрузка {DisplayName(vehicle)}...";
        statusLabel.Refresh();

        try
        {
            glControl.MakeCurrent();
            renderer.SelectVehicle(vehicle);
            yaw = 0f;
            pitch = 0f;
            showWireframe = false;
            UpdateStatusLabel();
            glControl.Invalidate();
        }
        catch (Exception exception)
        {
            vehicleSelector.SelectedIndex = renderer.ActiveVehicle == VehicleKind.Mazda6 ? 1 : 0;
            MessageBox.Show(
                this,
                exception.Message,
                "Не удалось загрузить модель",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            UpdateStatusLabel();
        }
        finally
        {
            UseWaitCursor = false;
            vehicleSelector.Enabled = true;
            toggleButton.Enabled = true;
            isChangingVehicle = false;
        }
    }

    private static string DisplayName(VehicleKind vehicle)
    {
        return vehicle == VehicleKind.Mazda6 ? "Mazda 6" : "Skoda Karoq 2018";
    }

    private void ToggleButton_Click(object? sender, EventArgs e)
    {
        showWireframe = !showWireframe;
        UpdateStatusLabel();
        glControl.Invalidate();
    }

    private void GlControl_MouseEnter(object? sender, EventArgs e)
    {
        if (!isDragging)
        {
            previousMousePosition = null;
        }
    }

    private void GlControl_MouseLeave(object? sender, EventArgs e)
    {
        if (!isDragging)
        {
            previousMousePosition = null;
        }
    }

    private void GlControl_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        isDragging = true;
        previousMousePosition = e.Location;
        glControl.Capture = true;
        glControl.Cursor = Cursors.SizeAll;
        glControl.Focus();
    }

    private void GlControl_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            EndMouseDrag();
        }
    }

    private void GlControl_MouseCaptureChanged(object? sender, EventArgs e)
    {
        if (!glControl.Capture)
        {
            isDragging = false;
            previousMousePosition = null;
            glControl.Cursor = Cursors.Default;
        }
    }

    private void GlControl_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!isDragging || (e.Button & MouseButtons.Left) == 0)
        {
            return;
        }

        if (previousMousePosition is Point previous)
        {
            var dx = e.X - previous.X;
            var dy = e.Y - previous.Y;
            if (dx != 0 || dy != 0)
            {
                yaw += dx * 0.012f;
                pitch = Math.Clamp(pitch + dy * 0.009f, -1.15f, 1.15f);
                glControl.Invalidate();
            }
        }

        previousMousePosition = e.Location;
    }

    private void EndMouseDrag()
    {
        isDragging = false;
        previousMousePosition = null;
        glControl.Cursor = Cursors.Default;
        glControl.Capture = false;
    }

    private void GlControl_Paint(object? sender, PaintEventArgs e)
    {
        if (renderer is null || !glControl.IsHandleCreated)
        {
            return;
        }

        glControl.MakeCurrent();
        renderer.Render(yaw, pitch, showWireframe);
        glControl.SwapBuffers();
    }

    private void GlControl_Resize(object? sender, EventArgs e)
    {
        if (renderer is null || glControl.ClientSize.Width <= 0 || glControl.ClientSize.Height <= 0)
        {
            return;
        }

        glControl.MakeCurrent();
        renderer.Resize(glControl.ClientSize.Width, glControl.ClientSize.Height);
        glControl.Invalidate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (renderer is not null && glControl.IsHandleCreated)
        {
            glControl.MakeCurrent();
            renderer.Dispose();
            renderer = null;
        }

        base.OnFormClosing(e);
    }

    private void UpdateStatusLabel()
    {
        toggleButton.Text = showWireframe ? "Сетка: включена" : "Сетка: выключена";

        if (renderer is null)
        {
            statusLabel.Text = "Загрузка модели...";
            return;
        }

        statusLabel.Text =
            $"{renderer.VehicleName}{Environment.NewLine}" +
            $"{renderer.VehicleDescription}{Environment.NewLine}{Environment.NewLine}" +
            $"{renderer.VertexCount:N0} вершин{Environment.NewLine}" +
            $"{renderer.TriangleCount:N0} полигонов";
        Text = $"{renderer.VehicleName} - WinForms + OpenTK";
    }
}
