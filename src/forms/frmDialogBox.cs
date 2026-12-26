using System;

using System.Collections.Generic;

using System.ComponentModel;

using System.Data;

using System.Drawing;

using System.Text;

using System.Windows.Forms;



namespace myseq

{

    public partial class frmDialogBox : Form

    {

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string dlgLabel { get { return label1.Text; } set { label1.Text = value; } }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string dlgTextBox { get { return textBox1.Text; } set { textBox1.Text = value; } }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string dlgTitle { get { return this.Text; } set { this.Text = value; } }

        public frmDialogBox()

        {

            InitializeComponent();

        }



        private void button2_Click(object sender, EventArgs e)

        {

            Close();

        }



        private void button1_Click(object sender, EventArgs e)

        {

            Close();

        }

    }

}