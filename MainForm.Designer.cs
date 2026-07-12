using OpenTK.Windowing.Common;
using OpenTK.WinForms;

namespace WinFormsOpenGLCube;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;
    private SplitContainer splitContainer = null!;
    private Label vehicleLabel = null!;
    private ComboBox vehicleSelector = null!;
    private Button toggleButton = null!;
    private Label statusLabel = null!;
    private GLControl glControl = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        splitContainer = new SplitContainer();
        vehicleLabel = new Label();
        vehicleSelector = new ComboBox();
        toggleButton = new Button();
        statusLabel = new Label();
        glControl = new GLControl(new GLControlSettings
        {
            API = ContextAPI.OpenGL,
            APIVersion = new Version(3, 3),
            Profile = ContextProfile.Core,
            Flags = ContextFlags.ForwardCompatible,
            NumberOfSamples = 4
        });

        ((System.ComponentModel.ISupportInitialize)splitContainer).BeginInit();
        splitContainer.Panel1.SuspendLayout();
        splitContainer.Panel2.SuspendLayout();
        splitContainer.SuspendLayout();
        SuspendLayout();

        splitContainer.Dock = DockStyle.Fill;
        splitContainer.FixedPanel = FixedPanel.Panel1;
        splitContainer.IsSplitterFixed = false;
        splitContainer.Location = new Point(0, 0);
        splitContainer.Name = "splitContainer";
        splitContainer.Panel1MinSize = 190;
        splitContainer.Panel2MinSize = 320;
        splitContainer.Size = new Size(1000, 650);
        splitContainer.SplitterDistance = 220;
        splitContainer.SplitterWidth = 6;
        splitContainer.TabIndex = 0;

        splitContainer.Panel1.BackColor = SystemColors.Control;
        splitContainer.Panel1.Padding = new Padding(16);
        splitContainer.Panel1.Controls.Add(statusLabel);
        splitContainer.Panel1.Controls.Add(toggleButton);
        splitContainer.Panel1.Controls.Add(vehicleSelector);
        splitContainer.Panel1.Controls.Add(vehicleLabel);
        splitContainer.Panel2.Controls.Add(glControl);

        vehicleLabel.Dock = DockStyle.Top;
        vehicleLabel.Location = new Point(16, 16);
        vehicleLabel.Name = "vehicleLabel";
        vehicleLabel.Size = new Size(188, 22);
        vehicleLabel.TabIndex = 0;
        vehicleLabel.Text = "Автомобиль";
        vehicleLabel.TextAlign = ContentAlignment.MiddleLeft;

        vehicleSelector.Dock = DockStyle.Top;
        vehicleSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        vehicleSelector.Enabled = false;
        vehicleSelector.FormattingEnabled = true;
        vehicleSelector.Items.AddRange(new object[]
        {
            "Skoda Karoq 2018",
            "Mazda 6",
        });
        vehicleSelector.Location = new Point(16, 38);
        vehicleSelector.Name = "vehicleSelector";
        vehicleSelector.Size = new Size(188, 23);
        vehicleSelector.TabIndex = 1;
        vehicleSelector.SelectedIndex = 0;
        vehicleSelector.SelectedIndexChanged += VehicleSelector_SelectedIndexChanged;

        toggleButton.Dock = DockStyle.Top;
        toggleButton.Enabled = false;
        toggleButton.Location = new Point(16, 61);
        toggleButton.Name = "toggleButton";
        toggleButton.Size = new Size(188, 42);
        toggleButton.TabIndex = 2;
        toggleButton.Text = "Сетка: выключена";
        toggleButton.UseVisualStyleBackColor = true;
        toggleButton.Click += ToggleButton_Click;

        statusLabel.Dock = DockStyle.Top;
        statusLabel.Location = new Point(16, 103);
        statusLabel.Name = "statusLabel";
        statusLabel.Padding = new Padding(0, 14, 0, 0);
        statusLabel.Size = new Size(188, 140);
        statusLabel.TabIndex = 3;
        statusLabel.Text = "Загрузка модели...";
        statusLabel.TextAlign = ContentAlignment.TopLeft;

        glControl.API = ContextAPI.OpenGL;
        glControl.APIVersion = new Version(3, 3);
        glControl.Dock = DockStyle.Fill;
        glControl.Flags = ContextFlags.ForwardCompatible;
        glControl.IsEventDriven = true;
        glControl.Location = new Point(0, 0);
        glControl.Name = "glControl";
        glControl.Profile = ContextProfile.Core;
        glControl.SharedContext = null;
        glControl.Size = new Size(774, 650);
        glControl.TabIndex = 0;
        glControl.Load += GlControl_Load;
        glControl.MouseCaptureChanged += GlControl_MouseCaptureChanged;
        glControl.MouseDown += GlControl_MouseDown;
        glControl.MouseEnter += GlControl_MouseEnter;
        glControl.MouseLeave += GlControl_MouseLeave;
        glControl.MouseMove += GlControl_MouseMove;
        glControl.MouseUp += GlControl_MouseUp;
        glControl.Paint += GlControl_Paint;
        glControl.Resize += GlControl_Resize;

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 650);
        Controls.Add(splitContainer);
        MinimumSize = new Size(720, 420);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "3D автомобили - WinForms + OpenTK";
        Load += MainForm_Load;

        splitContainer.Panel1.ResumeLayout(false);
        splitContainer.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)splitContainer).EndInit();
        splitContainer.ResumeLayout(false);
        ResumeLayout(false);
    }
}
