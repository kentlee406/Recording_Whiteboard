using System.Drawing;
using System.Windows.Forms;

namespace Recording_Whiteboard
{
    public class TextInputDialog : Form
    {
        private TextBox _textBox;
        private Button _btnOk;
        private Button _btnCancel;

        public string InputText => _textBox.Text;

        public TextInputDialog(Color textColor, float fontSize)
        {
            Text = "輸入文字";
            Size = new Size(400, 150);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            TopMost = true;

            _textBox = new TextBox
            {
                Location = new Point(10, 15),
                Size = new Size(360, 30),
                Font = new Font("Microsoft JhengHei", 14),
                ForeColor = textColor
            };

            _btnOk = new Button
            {
                Text = "確定",
                Location = new Point(210, 60),
                Size = new Size(75, 30),
                DialogResult = DialogResult.OK
            };

            _btnCancel = new Button
            {
                Text = "取消",
                Location = new Point(295, 60),
                Size = new Size(75, 30),
                DialogResult = DialogResult.Cancel
            };

            Controls.AddRange(new Control[] { _textBox, _btnOk, _btnCancel });
            AcceptButton = _btnOk;
            CancelButton = _btnCancel;
            ActiveControl = _textBox;
        }
    }
}
