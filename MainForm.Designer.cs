using OpenTK.Windowing.Common;
using OpenTK.WinForms;

namespace ModelsViewer;

partial class MainForm
{
    private readonly ComboBox selector = new();
    private readonly Button toggleButton = new();
    private readonly Button angleButton = new();
    private readonly Button resetButton = new();
    private readonly Label statusLabel = new();
    private readonly GLControl glControl = new(new GLControlSettings
    {
        API = ContextAPI.OpenGL,
        APIVersion = new Version(3, 3),
        Profile = ContextProfile.Core,
        Flags = ContextFlags.ForwardCompatible,
        NumberOfSamples = 4
    });

    private void InitializeComponent()
    {
        SuspendLayout();
        Text = "3D Models Viewer";
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1246, 696);
        MinimumSize = new Size(680, 510);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 31, 42);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10);

        var sidebar = new Panel
        {
            Dock = DockStyle.Left, Width = 246, Padding = new Padding(22, 24, 22, 12),
            AutoScroll = true
        };
        var muted = Color.FromArgb(168, 184, 203);
        var accent = Color.FromArgb(243, 198, 129);
        void AddRow(Control row, int height)
        {
            row.Dock = DockStyle.Top;
            row.Height = height;
            sidebar.Controls.Add(row);
            row.BringToFront();
        }

        AddRow(new Label { Text = "3D Models Viewer", Font = new Font(Font.FontFamily, 15, FontStyle.Bold) }, 64);
        AddRow(new Label { Text = "МОДЕЛЬ", ForeColor = accent, Font = new Font(Font, FontStyle.Bold) }, 29);
        selector.DropDownStyle = ComboBoxStyle.DropDownList;
        selector.FlatStyle = FlatStyle.Flat;
        selector.Enabled = false;
        selector.SelectedIndexChanged += SelectorChanged;
        AddRow(selector, 32);
        statusLabel.ForeColor = muted;
        statusLabel.Padding = new Padding(0, 16, 0, 0);
        statusLabel.Text = "Загрузка модели...";
        AddRow(statusLabel, 123);

        foreach (var button in new[] { toggleButton, angleButton, resetButton })
        {
            button.Enabled = false;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.FromArgb(46, 60, 79);
            AddRow(button, 42);
            AddRow(new Panel(), 8);
        }
        toggleButton.Text = "Показать сетку";
        toggleButton.Click += (_, _) => ToggleWireframe();
        angleButton.Text = "Вид под углом";
        angleButton.Click += (_, _) =>
        {
            ResetView();
            yaw = -.65f;
            pitch = .42f;
            zoom = .78f;
            pan = OpenTK.Mathematics.Vector2.Zero;
            glControl.Invalidate();
        };
        angleButton.Visible = false;
        resetButton.Text = "Сбросить вид";
        resetButton.Click += (_, _) => ResetView();
        AddRow(new Panel(), 23);
        AddRow(new Label { Text = "УПРАВЛЕНИЕ", ForeColor = accent, Font = new Font(Font, FontStyle.Bold) }, 32);
        AddRow(new Label
        {
            Text = "ЛКМ    Вращение\nПКМ    Перемещение\nКолесо    Масштаб\nДвойной щелчок    Центр\nHome    Сброс вида",
            ForeColor = muted
        }, 133);

        glControl.Name = "glControl";
        glControl.Dock = DockStyle.Fill;
        glControl.IsEventDriven = true;
        glControl.Load += LoadViewer;
        glControl.MouseCaptureChanged += (_, _) =>
        {
            if (!glControl.Capture) EndDrag();
        };
        glControl.MouseDown += StartDrag;
        glControl.MouseMove += DragView;
        glControl.MouseUp += (_, e) => { if (drag == e.Button) EndDrag(); };
        glControl.MouseWheel += ZoomView;
        glControl.MouseDoubleClick += FocusPoint;
        glControl.Paint += PaintView;
        glControl.Resize += ResizeView;
        Controls.Add(glControl);
        Controls.Add(sidebar);
        ResumeLayout(true);
    }
}
