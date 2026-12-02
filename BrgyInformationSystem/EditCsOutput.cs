using System.Windows.Forms;

namespace BrgyInformationSystem
{
    public partial class EditCsOutput : Form
    {
        public EditCsOutput()
        {
            InitializeComponent();
            guna2Button14.DialogResult = DialogResult.Yes;
            guna2Button6.DialogResult = DialogResult.Cancel;
            CancelButton = guna2Button6;
        }
    }
}
