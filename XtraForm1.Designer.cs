namespace PCs_Connectivity_Monitor
{
    partial class XtraForm1
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(XtraForm1));
            gridControl1 = new DevExpress.XtraGrid.GridControl();
            gridView1 = new DevExpress.XtraGrid.Views.Grid.GridView();
            btnStart = new DevExpress.XtraEditors.SimpleButton();
            pictureBox1 = new PictureBox();
            simpleButton2 = new DevExpress.XtraEditors.SimpleButton();
            labelControl1 = new DevExpress.XtraEditors.LabelControl();
            button1 = new Button();
            lblHardlock = new Label();
            label1 = new Label();
            pictureBox2 = new PictureBox();
            BTN_Sync = new DevExpress.XtraEditors.SimpleButton();
            textBox1 = new TextBox();
            ((System.ComponentModel.ISupportInitialize)gridControl1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)gridView1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)pictureBox2).BeginInit();
            SuspendLayout();
            // 
            // gridControl1
            // 
            gridControl1.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            gridControl1.Location = new Point(12, 100);
            gridControl1.MainView = gridView1;
            gridControl1.Name = "gridControl1";
            gridControl1.Size = new Size(927, 606);
            gridControl1.TabIndex = 0;
            gridControl1.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { gridView1 });
            // 
            // gridView1
            // 
            gridView1.GridControl = gridControl1;
            gridView1.Name = "gridView1";
            // 
            // btnStart
            // 
            btnStart.Anchor = AnchorStyles.Top;
            btnStart.ImageOptions.Image = (Image)resources.GetObject("btnStart.ImageOptions.Image");
            btnStart.Location = new Point(335, 57);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(137, 37);
            btnStart.TabIndex = 1;
            btnStart.Text = "Start";
            btnStart.Click += btnStart_Click;
            // 
            // pictureBox1
            // 
            pictureBox1.Anchor = AnchorStyles.Top;
            pictureBox1.BackColor = Color.Transparent;
            pictureBox1.Image = PCs_Connectivity_Monitor.Properties.Resources.Searching;
            pictureBox1.Location = new Point(387, 364);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(176, 119);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabIndex = 3;
            pictureBox1.TabStop = false;
            pictureBox1.Visible = false;
            // 
            // simpleButton2
            // 
            simpleButton2.Anchor = AnchorStyles.Top;
            simpleButton2.ImageOptions.Image = (Image)resources.GetObject("simpleButton2.ImageOptions.Image");
            simpleButton2.Location = new Point(478, 57);
            simpleButton2.Name = "simpleButton2";
            simpleButton2.Size = new Size(137, 37);
            simpleButton2.TabIndex = 4;
            simpleButton2.Text = "Exit";
            simpleButton2.Click += simpleButton2_Click;
            // 
            // labelControl1
            // 
            labelControl1.Anchor = AnchorStyles.Top;
            labelControl1.Appearance.Font = new Font("Tahoma", 24F, FontStyle.Bold, GraphicsUnit.Point, 0);
            labelControl1.Appearance.Options.UseFont = true;
            labelControl1.LineVisible = true;
            labelControl1.Location = new Point(286, 12);
            labelControl1.Name = "labelControl1";
            labelControl1.Size = new Size(379, 39);
            labelControl1.TabIndex = 5;
            labelControl1.Text = "TMP Datasheet Checker";
            // 
            // button1
            // 
            button1.Anchor = AnchorStyles.Top;
            button1.Location = new Point(161, 28);
            button1.Name = "button1";
            button1.Size = new Size(75, 23);
            button1.TabIndex = 6;
            button1.Text = "button1";
            button1.UseVisualStyleBackColor = true;
            button1.Visible = false;
            button1.Click += button1_Click;
            // 
            // lblHardlock
            // 
            lblHardlock.Anchor = AnchorStyles.Top;
            lblHardlock.AutoSize = true;
            lblHardlock.Location = new Point(630, 67);
            lblHardlock.Name = "lblHardlock";
            lblHardlock.Size = new Size(35, 13);
            lblHardlock.TabIndex = 7;
            lblHardlock.Text = "label1";
            // 
            // label1
            // 
            label1.Anchor = AnchorStyles.Bottom;
            label1.AutoSize = true;
            label1.BackColor = Color.Transparent;
            label1.ForeColor = Color.MediumBlue;
            label1.Location = new Point(361, 709);
            label1.Name = "label1";
            label1.Size = new Size(228, 13);
            label1.TabIndex = 8;
            label1.Text = "Developed by the Central Electrical Test Team";
            // 
            // pictureBox2
            // 
            pictureBox2.BackColor = Color.Transparent;
            pictureBox2.Image = PCs_Connectivity_Monitor.Properties.Resources.sews_logo;
            pictureBox2.Location = new Point(12, 12);
            pictureBox2.Name = "pictureBox2";
            pictureBox2.Size = new Size(104, 84);
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox2.TabIndex = 9;
            pictureBox2.TabStop = false;
            // 
            // BTN_Sync
            // 
            BTN_Sync.Anchor = AnchorStyles.Top;
            BTN_Sync.ImageOptions.Image = (Image)resources.GetObject("BTN_Sync.ImageOptions.Image");
            BTN_Sync.Location = new Point(161, 57);
            BTN_Sync.Name = "BTN_Sync";
            BTN_Sync.Size = new Size(168, 37);
            BTN_Sync.TabIndex = 10;
            BTN_Sync.Text = "Synchronize Datasheets";
            BTN_Sync.Click += BTN_Sync_Click;
            // 
            // textBox1
            // 
            textBox1.Location = new Point(732, 12);
            textBox1.Name = "textBox1";
            textBox1.Size = new Size(129, 21);
            textBox1.TabIndex = 11;
            // 
            // XtraForm1
            // 
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(951, 731);
            ControlBox = true;
            Controls.Add(textBox1);
            Controls.Add(BTN_Sync);
            Controls.Add(pictureBox2);
            Controls.Add(label1);
            Controls.Add(lblHardlock);
            Controls.Add(button1);
            Controls.Add(labelControl1);
            Controls.Add(simpleButton2);
            Controls.Add(pictureBox1);
            Controls.Add(btnStart);
            Controls.Add(gridControl1);
            FormBorderStyle = FormBorderStyle.Sizable;
            Name = "XtraForm1";
            ShowInTaskbar = true;
            ShowOnTopMode = DevExpress.XtraWaitForm.ShowFormOnTopMode.AboveAll;
            Text = "SEWS-E // CET // TMP Datasheet Checker V2.1.0";
            WindowState = FormWindowState.Maximized;
            Load += XtraForm1_Load;
            ((System.ComponentModel.ISupportInitialize)gridControl1).EndInit();
            ((System.ComponentModel.ISupportInitialize)gridView1).EndInit();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            ((System.ComponentModel.ISupportInitialize)pictureBox2).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private DevExpress.XtraGrid.GridControl gridControl1;
        private DevExpress.XtraGrid.Views.Grid.GridView gridView1;
        private DevExpress.XtraEditors.SimpleButton btnStart;
        private PictureBox pictureBox1;
        private DevExpress.XtraEditors.SimpleButton simpleButton2;
        private DevExpress.XtraEditors.LabelControl labelControl1;
        private Button button1;
        private Label lblHardlock;
        private Label label1;
        private PictureBox pictureBox2;
        private DevExpress.XtraEditors.SimpleButton BTN_Sync;
        private TextBox textBox1;
    }
}