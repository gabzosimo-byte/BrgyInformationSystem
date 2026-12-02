using System.Windows.Forms;

namespace BrgyInformationSystem
{
    public partial class Logout : Form
    {
        public Logout()
        {
            InitializeComponent();
            guna2Button14.DialogResult = DialogResult.Yes;
            guna2Button6.DialogResult = DialogResult.Cancel;
            CancelButton = guna2Button6;
        }
    }
}
