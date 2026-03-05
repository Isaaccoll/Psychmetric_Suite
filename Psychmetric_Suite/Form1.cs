namespace Psychmetric_Suite
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void toolsToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void groupBourdonTestToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (BourdonTest bourdonTest = new BourdonTest())
            {
                bourdonTest.ShowDialog();
            }
        }

        private void wAFVVigiToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (WafvVigilanceTest wafvVigi = new WafvVigilanceTest())
            {
                wafvVigi.ShowDialog();
            }
        }

        private void tEAOccTestToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (TeaOccTest teaOccTest = new TeaOccTest())
            {
                teaOccTest.ShowDialog();
            }
        }

        private void sCAATTestToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (ScaatTest scaatTest = new ScaatTest())
            {
                scaatTest.ShowDialog();
            }
        }
    }
}
