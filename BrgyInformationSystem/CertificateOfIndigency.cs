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
    public partial class CertificateOfIndigency: Form
    {
        public CertificateOfIndigency()
        {
            InitializeComponent();
            btnPrint.Click += (s, e) => WorkflowUi.Run(this, () => CertificatePrinting.Print(this));
        }
    }
}
