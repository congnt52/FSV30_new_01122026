using System;
using System.Collections.Generic;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using System.Reflection.Emit;

namespace _5GAutoTool
{
    public enum TestcaseStatus
    {
        pending, 
        passed,
        failed,
        na,
    }
    public class TestcaseNode: TreeNode
    {
        public string Name { get; set; }
        public TestcaseStatus Status { get; set; } 
        public Color TextColor { get; set; }
        public string ImageKey { get; set; }
        public TreeNode TreeNode { get; set; }
        public DataTable Parameters { get; set; }

        public TestcaseNode(string name, TestcaseStatus status = TestcaseStatus.pending)
        {
            Name = name;
            Status = status;
            TextColor = Color.Black; // Default color for pending status            
            ImageKey = "pending"; // Default icon for pending status
            TreeNode = new TreeNode(name)
            {
                ForeColor = TextColor,
                ImageKey = ImageKey,
                SelectedImageKey = ImageKey
            };
            Parameters = new DataTable();
            UpdateStatus(status);
        }

        public void UpdateStatus(TestcaseStatus status)
        {
            Status = status;
            switch (status)
            {
                case TestcaseStatus.passed:
                    TextColor = Color.Green;
                    ImageKey = "passed";
                    break;
                case TestcaseStatus.failed:
                    TextColor = Color.Red;
                    ImageKey = "failed";
                    break;
                case TestcaseStatus.pending:
                    TextColor = Color.Black;
                    ImageKey = "pending";
                    break;
                default:
                    TextColor = Color.Gray;
                    ImageKey = "";
                    break;
            }

            TreeNode.ForeColor = TextColor;
            TreeNode.ImageKey = ImageKey;
            TreeNode.SelectedImageKey = ImageKey;
        }

        public void PopulateTreeViewFromExcel(string filePath, System.Windows.Forms.TreeView trvTestcase)
        {
            // Create an instance of Excel application
            Excel.Application excelApp = new Excel.Application();
            Excel.Workbook workbook = null;
            Excel.Worksheet worksheet = null;

            try
            {
                excelApp = new Excel.Application();
                workbook = excelApp.Workbooks.Open(filePath);

                // Ensure there is at least one sheet in the workbook
                if (workbook.Sheets.Count == 0)
                {
                    MessageBox.Show("No sheets in the workbook.");
                    return;
                }
                trvTestcase.Nodes.Clear();
                worksheet = (Excel.Worksheet)workbook.Sheets[1];
                Excel.Range usedRange = worksheet.UsedRange;

                // Read headers from the first row
                int headerCount = usedRange.Columns.Count;
                string[] headers = new string[headerCount];
                for (int i = 1; i <= headerCount; i++)
                {
                    headers[i - 1] = usedRange.Cells[1, i].Value?.ToString() ?? string.Empty;
                }

                TreeNode rootNode = new TreeNode(usedRange.Cells[2, 1].Value?.ToString() ?? "Root");
                var nodeDictionary = new Dictionary<int, TreeNode>(); // Dictionary to keep nodes by their level

                // Read data and populate TreeView
                for (int row = 3; row <= usedRange.Rows.Count; row++)
                {
                    string nodeName = worksheet.Cells[row, 1].Value.ToString();
                    if (string.IsNullOrEmpty(nodeName)) continue;

                    int level = nodeName.TakeWhile(c => c == '+').Count();
                    Console.WriteLine($"Name: {nodeName} \tLevel:{level}");
                    string trimmedNodeName = nodeName.TrimStart('+').Trim();

                    TestcaseNode testcaseNode = new TestcaseNode(trimmedNodeName);

                    for (int col = 2; col <= headerCount; col++)
                    {
                        testcaseNode.Parameters.Columns.Add(headers[col - 1]);
                    }
                    //Console.WriteLine($"{testcaseNode}: Header = {string.Join("\t", testcaseNode.Parameters.Columns.Cast<DataColumn>().Select(header => header.ToString()))}");
                    DataRow rowTable = testcaseNode.Parameters.NewRow();
                    for (int col = 2; col <= headerCount; col++)
                    {
                        rowTable[col - 2] = usedRange.Cells[row, col].Value?.ToString() ?? string.Empty;
                    }
                    testcaseNode.Parameters.Rows.Add(rowTable);
                    //string result = string.Join(Environment.NewLine, testcaseNode.Parameters.Rows.Cast<DataRow>().Select(row => string.Join(", ", row.ItemArray)));
                    //Console.WriteLine($"{testcaseNode}: Parameter = {result}");
                    TreeNode newNode = new TreeNode(testcaseNode.Name)
                    {
                        Tag = testcaseNode,
                        Checked = true,
                    };

                    // Add the node to the TreeView based on its level
                    if (level == 1)
                    {
                        rootNode.Nodes.Add(newNode);
                    }
                    else
                    {
                        if (nodeDictionary.TryGetValue(level - 1, out TreeNode parentNode))
                        {
                            parentNode.Nodes.Add(newNode);
                        }
                    }

                    // Update the dictionary with the new node
                    nodeDictionary[level] = newNode;
                }
                // Add the root node to the TreeView
                trvTestcase.Nodes.Add(rootNode);

                if (trvTestcase.Nodes.Count > 0)
                {
                    trvTestcase.Nodes[0].Checked = true;
                }

                // Expand all nodes
                trvTestcase.Nodes[0].EnsureVisible();
                trvTestcase.ExpandAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading Excel data: " + ex.Message);
            }
            finally
            {
                // Clean up
                workbook?.Close(false);
                excelApp.Quit();

                System.Runtime.InteropServices.Marshal.ReleaseComObject(worksheet);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp);
            }
        }
        //private TreeNode FindParentNode(TreeNode rootNode, int prefixLength)
        //{
        //    // Find the appropriate parent node based on prefix length
        //    foreach (TreeNode node in rootNode.Nodes)
        //    {
        //        if (node.Text.Length == prefixLength)
        //        {
        //            return node;
        //        }
        //        TreeNode childNode = FindParentNode(node, prefixLength);
        //        if (childNode != null)
        //        {
        //            return childNode;
        //        }
        //    }
        //    return null;
        //}

        //public static void ShowParameters(DataGridView dtGridView,  TestcaseNode testcaseNode)
        //{
        //    //DataTable transposedTable = TransposeTable(testcaseNode.Parameters);
        //    //dtGridView.DataSource = transposedTable;
        //    dtGridView.DataSource = testcaseNode.Parameters;
        //    // Display the DataTable in the DataGridView                
        //    dtGridView.AutoResizeColumns((DataGridViewAutoSizeColumnsMode)ColumnHeaderAutoResizeStyle.ColumnContent);
        //}

        public static DataTable TransposeTable(DataTable originalTable)
        {
            DataTable transposedTable = new DataTable();

            transposedTable.Columns.Add("ITEM");
            transposedTable.Columns.Add("VALUE");

            for (int i = 0; i < originalTable.Columns.Count; i++)
            {
                DataRow newRow = transposedTable.NewRow();
                newRow[0] = originalTable.Columns[i].ColumnName; // Label the row with the original column header
                for (int j = 0; j < originalTable.Rows.Count; j++)
                {
                    newRow[j + 1] = originalTable.Rows[j][i];
                }
                transposedTable.Rows.Add(newRow);
            }

            return transposedTable;
        }
    }
}
