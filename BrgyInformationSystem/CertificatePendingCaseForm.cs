using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BrgyInformationSystem
{
    public partial class CertificatePendingCaseForm: Form
    {
        public CertificatePendingCaseForm()
        {
            InitializeComponent();
            btnPrint.Click += (s, e) => WorkflowUi.Run(this, () => CertificatePrinting.Print(this));
        }

        private void label7_Click(object sender, EventArgs e)
        {

        }
    }
}
