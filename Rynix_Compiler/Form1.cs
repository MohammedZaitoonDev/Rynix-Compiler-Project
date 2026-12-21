using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Rynix_Compiler
{
    public partial class Form1 : Form
    {
        private TreeView treeView1 = null!;
        private Label label3 = null!;
        private DataGridView dataGridView2 = null!;
        private Label label4 = null!;

        public Form1()
        {
            InitializeComponent();
            InitializeAdditionalViews();
        }

        private void InitializeAdditionalViews()
        {
            // تنظيم أماكن العناصر الحالية عشان المساحة تكفي الـ Symbol Table
            textBox1.Location = new Point(12, 35);
            textBox1.Size = new Size(380, 520);

            button1.Location = new Point(12, 575);
            button1.Size = new Size(180, 55);

            button2.Location = new Point(212, 575);
            button2.Size = new Size(180, 55);

            dataGridView1.Location = new Point(405, 35);
            dataGridView1.Size = new Size(280, 350);

            label2.Location = new Point(855, 398);
            textBox2.Location = new Point(855, 420);
            textBox2.Size = new Size(400, 235);

            // Parse Tree
            label3 = new Label
            {
                AutoSize = true,
                Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Bold, GraphicsUnit.Point, 0),
                Location = new Point(700, 14),
                Name = "label3",
                Text = "Parse Tree"
            };
            this.Controls.Add(label3);

            treeView1 = new TreeView
            {
                Name = "treeView1",
                Location = new Point(700, 35),
                Size = new Size(555, 350)
            };
            this.Controls.Add(treeView1);
            treeView1.BringToFront();

            // Symbol Table
            label4 = new Label
            {
                AutoSize = true,
                Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Bold, GraphicsUnit.Point, 0),
                Location = new Point(405, 398),
                Name = "label4",
                Text = "Symbol Table"
            };
            this.Controls.Add(label4);

            dataGridView2 = new DataGridView
            {
                Name = "dataGridView2",
                Location = new Point(405, 420),
                Size = new Size(435, 235),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                ReadOnly = true,
                AllowUserToAddRows = false
            };
            dataGridView2.Columns.Add("SymbolName", "Name");
            dataGridView2.Columns.Add("SymbolType", "Type");
            dataGridView2.Columns.Add("SymbolKind", "Kind");
            dataGridView2.Columns.Add("SymbolScope", "Scope");
            this.Controls.Add(dataGridView2);
            dataGridView2.BringToFront();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            textBox2.Clear();
            treeView1.Nodes.Clear();
            dataGridView1.Rows.Clear();
            dataGridView2.Rows.Clear();

            string Code = textBox1.Text;
            Rynix_Compiler.Start_Compiling(Code);

            PrintTokens();

            if (Rynix_Compiler.treeroot != null)
            {
                treeView1.Nodes.Add(Rynix_Compiler.treeroot.ToWinFormsTreeNode());
                treeView1.ExpandAll();
            }

            PrintSymbolTable();
            PrintErrors();
        }

        void PrintTokens()
        {
            dataGridView1.Rows.Clear();
            for (int i = 0; i < Rynix_Compiler.Rynix_Scanner.Tokens.Count; i++)
            {
                dataGridView1.Rows.Add(
                    Rynix_Compiler.Rynix_Scanner.Tokens[i].lex,
                    Rynix_Compiler.Rynix_Scanner.Tokens[i].token_type
                );
            }
        }

        void PrintSymbolTable()
        {
            dataGridView2.Rows.Clear();
            foreach (var sym in Rynix_Compiler.symbolTable.Symbols)
            {
                dataGridView2.Rows.Add(sym.Name, sym.Type, sym.Kind, sym.Scope);
            }
        }

        void PrintErrors()
        {
            for (int i = 0; i < Errors.Error_List.Count; i++)
            {
                textBox2.Text += Errors.Error_List[i];
                textBox2.Text += Environment.NewLine;
            }
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void textBox2_TextChanged(object sender, EventArgs e) { }

        private void button2_Click(object sender, EventArgs e)
        {
            textBox1.Clear();
            textBox2.Clear();
            dataGridView1.Rows.Clear();
            dataGridView2.Rows.Clear();
            treeView1.Nodes.Clear();
            Errors.Error_List.Clear();
            Rynix_Compiler.TokenStream?.Clear();
        }
    }
}