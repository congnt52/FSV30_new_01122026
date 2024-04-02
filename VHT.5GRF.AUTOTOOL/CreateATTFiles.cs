using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using CsvHelper.Configuration;
using CsvHelper;
using System.Globalization;

namespace _5GAutoTool
{
    public partial class CreateATTFiles : Form
    {
        public CreateATTFiles()
        {
            InitializeComponent();
        }
        private Form5GAT mainForm = null;
        string ucorSource = "";
        public CreateATTFiles(Form callingForm)
        {
            mainForm = callingForm as Form5GAT;
            InitializeComponent();
        }
        private void btnSelectFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "All Files (*.*)|*.*";
            openFileDialog.Multiselect = false;

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                textBoxFilePath.Text = openFileDialog.FileName;
            }
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            string filePath = textBoxFilePath.Text;
            string fileName = Path.GetFileNameWithoutExtension(filePath);
            string directoryPath;            
            if (chckSameFolder.Checked)
            {
                directoryPath = Path.GetDirectoryName(filePath);
                createUCORFile(filePath, directoryPath, 0, true);
            }
            else
            {
                FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();

                if (folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    directoryPath = folderBrowserDialog.SelectedPath;
                    createUCORFile(filePath, directoryPath, 0, true);
                }
            }
            
            this.Close();
        }
        private void createUCORFile(string source, string destination, int commentLineRows, bool absConvert)
        {
            //string directoryPath = Path.GetDirectoryName(source);
            string fileName = Path.GetFileNameWithoutExtension(source);
            string output = Path.Combine(destination, fileName + "_UCOR.csv");
            createCSVFileFromSource(source, output,0,true);

        }

        //file uco cho sgs100A
        //tao file .csv khong co header

        //private void duplicateFilesToFolder(string filePath, string folder, string extension)
        //{
        //    try
        //    {
        //        string directoryPath = Path.GetDirectoryName(filePath);
        //        string fileName = Path.GetFileNameWithoutExtension(filePath);
        //        string fileExtension = Path.GetExtension(filePath);

        //        int start = int.Parse(textBoxStartIndex.Text);
        //        int end = int.Parse(textBoxEndIndex.Text);

        //        string prefix = textBoxPrefix.Text;

        //        for (int i = start; i <= end; i++)
        //        {
        //            string newFileName = $"{prefix}{i}{fileExtension}";
        //            string newPath = Path.Combine(folder, newFileName);
        //            File.Copy(filePath, newPath);
        //        }

        //        MessageBox.Show("Files duplicated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        //    }
        //    catch
        //    {
        //        MessageBox.Show("Files duplicated got error!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Information);
        //    }

        //}

        private static void createCSVFileFromSource(string input, string output, int dataFromLine, bool absConvert = false)
        {
            try
            {
                var csvConfig = new CsvConfiguration(CultureInfo.CurrentCulture)
                {
                    HasHeaderRecord = false,
                    AllowComments = true
                };

                // Define multiple comment characters
                csvConfig.Comment = '#';
                csvConfig.Comment = '!'; // Overwrite the comment character to '!' (or add additional comments)

                // Read all lines from the input CSV file using CsvHelper
                using (var reader = new StreamReader(input))
                using (var csv = new CsvReader(reader, csvConfig))
                {
                    // Skip comment lines
                    while (dataFromLine > 0)
                    {
                        reader.ReadLine();
                        dataFromLine--;
                    }

                    // Read the records
                    var records = new List<string>();
                    while (csv.Read())
                    {
                        // check if Line data is not a numeric Value
                        while (isNotNumericValue(csv))
                        {
                            reader.ReadLine();
                            dataFromLine--;
                        }

                        // Extract the data from columns 1 and 2
                        var value1 = csv.GetField<double>(0).ToString();
                        var tmp = csv.GetField<double>(1);
                        var value2 = absConvert ? Math.Abs(tmp).ToString() : tmp.ToString(); // Take absolute value of column 2
                        var record = $"{value1};{value2}";
                        Console.WriteLine($"{value1}, {value2} ");
                        // Add the record to the list
                        records.Add(record);
                    }

                    //Write the extracted data to a new CSV file
                    using (var writer = new StreamWriter(output))
                    using (var csvWriter = new CsvWriter(writer, csvConfig))
                    {
                        // Write the records to the output CSV file
                        foreach (var record in records)
                        {
                            csvWriter.WriteField(record);
                            csvWriter.NextRecord();
                        }
                    }
                }
                MessageBox.Show("Files created successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception e)
            {
                MessageBox.Show("Files created Fail! " + e, "Error", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

    //private void createCSVFileFromSource(string input, string output, int dataFromLine, bool absConvert=false)
    //{
    //    try
    //    {
    //        var csvConfig = new CsvConfiguration(CultureInfo.CurrentCulture)
    //        {
    //            HasHeaderRecord = false,
    //            AllowComments = true
    //        };

    //        // Define multiple comment characters
    //        csvConfig.Comment = '#';
    //        csvConfig.Comment = '!'; // Overwrite the comment character to '!' (or add additional comments)

    //        // Read all lines from the input CSV file using CsvHelper
    //        using (var reader = new StreamReader(input))
    //        using (var csv = new CsvReader(reader, csvConfig))
    //        {
    //            // Read to header row
    //            csv.Read();

    //            // Skip comment lines and header row
    //            csv.ReadHeader();

    //            // Read the records
    //            var records = new List<string[]>();
    //            while (csv.Read())
    //            {
    //                // Check if the current row indicates the end of data
    //                if (IsEndOfData(csv))
    //                {
    //                    break;
    //                }
    //                // Extract the data from columns 1 and 2
    //                var value1 = csv.GetField<double>(0).ToString();
    //                var tmp = csv.GetField<double>(1);
    //                var value2 = absConvert ? Math.Abs(tmp).ToString() : tmp.ToString(); // Take absolute value of column 2
    //                var record = new string[] { value1, value2 };
    //                Console.WriteLine($"{value1}, {value2} ");
    //                // Add the record to the list
    //                //records.Add(record);
    //                records.Add(string.Join(";", record));
    //            }

    //            //Write the extracted data to a new CSV file
    //            using (var writer = new StreamWriter(output))
    //            using (var csvWriter = new CsvWriter(writer, csvConfig))
    //            {
    //                // Write the records to the output CSV file
    //                csvWriter.WriteRecords(records);
    //            }
    //        }
    //        MessageBox.Show("Files created successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
    //    }
    //    catch(Exception e)
    //    {
    //        MessageBox.Show("Files created Fail! " + e, "Error", MessageBoxButtons.OK, MessageBoxIcon.Information);
    //    }

    //}
    static bool isNotNumericValue(CsvReader csv)
        {
            return !csv.TryGetField<double>(0, out _) && !csv.TryGetField<double>(1, out _);
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
