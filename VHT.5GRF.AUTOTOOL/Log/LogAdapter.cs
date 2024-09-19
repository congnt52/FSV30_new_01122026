using Agilent.SA.Vsa;
using Renci.SshNet.Messages;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace _5GAutoTool
{
    public enum LogLevel : uint
    {
        ERROR,
        WARN,
        SUCCESS,
        INFO,
        FAILED,
        DASH,
    }
    public class LogAdapter
    {
        private ListView _listView;
        private TextBox _searchTextBox;
        private Label _searchCountLabel;
        private List<int> _searchResults;
        private int _currentResultIndex;

        public Form5GAT mainForm;



        private Color searchColorResult = Color.Purple;
        private Color selectResultColor = Color.Blue;

        private static LogAdapter instance;

        public LogAdapter(ListView listView, TextBox searchTextBox, Label searchCountLabel, Button preButton, Button nextButton)
        {
            _listView = listView;
            _searchTextBox = searchTextBox;
            _searchCountLabel = searchCountLabel;

            _searchTextBox.TextChanged += SearchTextBox_TextChanged;
            preButton.Click += btnPre_Click;
            nextButton.Click += btnNext_Click;
        }

        public LogAdapter(ListView listView, Form5GAT mainForm)
        {            
            this.mainForm = mainForm;
            _listView = listView;
            _listView.Columns.Clear();
        }


        public void setInstance(LogAdapter lat)
        {
            instance = lat;
        }

        private LogAdapter() { }

        public static LogAdapter Instance
        {
            get
            {
                if (instance == null)
                {
                    return new LogAdapter();
                }
                return instance;
            }
        }

        private void SearchTextBox_TextChanged(object sender, EventArgs e)
        {
            ClearSearchHighlights();

            string searchText = _searchTextBox.Text;

            if (!string.IsNullOrEmpty(searchText))
            {
                int searchCount = SearchAndHighlight(searchText);
                _searchCountLabel.Text = $"{searchCount} Results";
            }
            else
            {
                _searchCountLabel.Text = "0 Results";
            }
        }

        private int SearchAndHighlight(string searchText)
        {
            _searchResults = new List<int>();
            _currentResultIndex = -1;

            int searchCount = 0;

            foreach (ListViewItem item in _listView.Items)
            {
                if (item.SubItems[2].Text.Contains(searchText))
                {
                    _searchResults.Add(item.Index);
                    searchCount++;
                    item.BackColor = searchColorResult;
                }
            }

            if (_searchResults.Count > 0)
            {
                _currentResultIndex = 0;
                SelectSearchResult(_currentResultIndex);
            }
            else
            {
                ClearSearchHighlights();
            }

            return searchCount;
        }

        private void btnPre_Click(object sender, EventArgs e)
        {
            if (_currentResultIndex > 0)
            {
                _currentResultIndex--;
                SelectSearchResult(_currentResultIndex);
            }
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            if (_currentResultIndex < _searchResults.Count - 1)
            {
                _currentResultIndex++;
                SelectSearchResult(_currentResultIndex);
            }
        }

        private void SelectSearchResult(int index)
        {
            if (index >= 0 && index < _searchResults.Count)
            {
                _listView.Items[_searchResults[index]].EnsureVisible();
                _listView.Items[_searchResults[index]].Selected = true;
                _listView.Focus();

                _searchCountLabel.Text = $"{index + 1}/{_searchResults.Count} Results";
            }
        }

        private void ClearSearchHighlights()
        {
            foreach (ListViewItem item in _listView.Items)
            {
                item.BackColor = _listView.BackColor;
            }
        }

        //print table to consle
        public void PrintTable(List<string> headers, List<string[]> data)
        {
            // Calculate column widths
            int[] columnWidths = GetColumnWidths(headers, data);

            // Print separator
            PrintSeparator(columnWidths);
            // Print headers
            PrintRow(headers.ToArray(), columnWidths);

            // Print separator
            PrintSeparator(columnWidths);

            // Print data rows
            foreach (var row in data)
            {
                PrintRow(row, columnWidths);
            }
            // Print separator
            PrintSeparator(columnWidths);
        }

        private int[] GetColumnWidths(List<string> headers, List<string[]> data)
        {
            int numberOfColumns = headers.Count;
            int[] columnWidths = new int[numberOfColumns];

            // Initialize column widths to header lengths
            for (int i = 0; i < numberOfColumns; i++)
            {
                columnWidths[i] = headers[i].Length;
            }

            // Adjust column widths based on data
            foreach (var row in data)
            {
                for (int i = 0; i < numberOfColumns; i++)
                {
                    columnWidths[i] = (row[i]!=null)? Math.Max(columnWidths[i], row[i].Length) : columnWidths[i];
                    columnWidths[i]+=1;
                }
            }
            return columnWidths;
        }
        private void PrintRow(string[] row, int[] columnWidths)
        {
            string rowData = "";
            for (int i = 0; i < row.Length; i++)
            {
                //Console.Write(row[i].PadRight(columnWidths[i] + 2));
                string tmpData = row[i]??"";
                rowData += tmpData.PadRight(columnWidths[i]);
            }
            Log(rowData, LogLevel.DASH);
        }

        private void PrintSeparator(int[] columnWidths)
        {
            string separator = "";
            foreach (var width in columnWidths)
            {
                separator += new string('-', width);
            }
            Log(separator, LogLevel.DASH);
        }

        public void SaveLogToFile(string fileName)
        {
            using (StreamWriter writer = new StreamWriter(fileName))
            {
                foreach (ListViewItem item in _listView.Items)
                {
                    // Write each item and its subitems to the file, separated by tabs
                    writer.WriteLine(string.Join("\t", item.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(subItem => subItem.Text)));
                }
            }
        }
        public async void Log(string text, LogLevel logLevel = LogLevel.INFO)
        {
            switch (logLevel)
            {
                case LogLevel.ERROR:
                    await Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.ERROR, text);
                    break;
                case LogLevel.WARN:
                    await Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.WARN, text);
                    break;
                case LogLevel.SUCCESS:
                    await Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.SUCCESS, text);
                    break;
                case LogLevel.FAILED:
                    await Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.FAILED, text);
                    break;
                case LogLevel.INFO:
                    await Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.INFO, text);
                    break;
                case LogLevel.DASH:
                    await Append("-----", LogLevel.DASH, text);
                    break;
            }

        }

        //private void Info(string logMessage)
        //{
        //    await Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.INFO, logMessage);
        //}

        //private void Error(string logMessage)
        //{
        //    Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.ERROR, logMessage);
        //}

        //private void Warn(string logMessage)
        //{
        //    Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.WARN, logMessage);
        //}

        //private void Success(string logMessage)
        //{
        //    Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.SUCCESS, logMessage);
        //}
        //private void Failed(string logMessage)
        //{
        //    Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm.ss"), LogLevel.FAILED, logMessage);
        //}
        //private void Dash(string title = "")
        //{
        //    Append("-----", LogLevel.DASH, title);
        //}
        private async Task Append(string timestamp, LogLevel logLevel, string logMessage)
        {
            await Task.Run(() =>
            {
                if (_listView.InvokeRequired)
                {
                    _listView.Invoke(new Action(() => AddLogToListView(timestamp, logLevel, logMessage)));
                }
                else
                {
                    AddLogToListView(timestamp, logLevel, logMessage);
                }
            });

            // Save to log file
            await SaveLogToFile(timestamp, logLevel, logMessage); ;
        }
        //private void Append(string timestamp, LogLevel logLevel, string logMessage)
        //{
        //    //Task.Run(() =>
        //    //{
        //    //    if (_listview.invokerequired)
        //    //    {
        //    //        _listview.invoke(new action(() =>
        //    //        {
        //    //            addlogtolistview(timestamp, loglevel, logmessage);
        //    //        }));
        //    //    }
        //    //    else
        //    //    {
        //    //        addlogtolistview(timestamp, loglevel, logmessage);
        //    //    }
        //    //});
        //    if (_listView.InvokeRequired)
        //    {
        //        _listView.Invoke(new Action(() =>
        //        {
        //            AddLogToListView(timestamp, logLevel, logMessage);
        //        }));
        //    }
        //    else
        //    {
        //        AddLogToListView(timestamp, logLevel, logMessage);
        //    }

        //    //_listView.Invoke((MethodInvoker)delegate
        //    //{
        //    //    _listView.BeginUpdate();

        //    //    ListViewItem newItem = new ListViewItem(timestamp);
        //    //    string logLvl = (logLevel != LogLevel.DASH)? $"[{logLevel}]" : "";
        //    //    newItem.SubItems.Add(logLvl);
        //    //    newItem.SubItems.Add(logMessage);
        //    //    newItem.ForeColor = GetLogLevelColor(logLevel);
        //    //    _listView.Items.Add(newItem);
        //    //    _listView.AutoResizeColumns(ColumnHeaderAutoResizeStyle.ColumnContent);
        //    //    // Scroll to the last item
        //    //    _listView.EnsureVisible(_listView.Items.Count - 1);

        //    //    _listView.EndUpdate();

        //    //    //save to log file
        //    //    try
        //    //    {
        //    //        SaveLogToFile(timestamp, logLvl, logMessage);
        //    //    }
        //    //    catch (Exception ex)
        //    //    {
        //    //        Log("Error saving log to file: " + ex.Message,  LogLevel.ERROR);
        //    //    }
        //    //});
        //}
        private void AddLogToListView(string timestamp, LogLevel logLevel, string logMessage)
        {
            _listView.BeginUpdate();

            ListViewItem newItem = new ListViewItem(timestamp);
            string logLvl = (logLevel != LogLevel.DASH) ? $"[{logLevel}]" : "------";
            newItem.SubItems.Add(logLvl);
            newItem.SubItems.Add(logMessage);
            newItem.ForeColor = GetLogLevelColor(logLevel);
            _listView.Items.Add(newItem);
            _listView.AutoResizeColumns(ColumnHeaderAutoResizeStyle.ColumnContent);
            // Scroll to the last item
            _listView.EnsureVisible(_listView.Items.Count - 1);

            _listView.EndUpdate();

            ////save to log file
            //try
            //{
            //    SaveLogToFile(timestamp, logLvl, logMessage);
            //}
            //catch (Exception ex)
            //{
            //    Log("Error saving log to file: " + ex.Message, LogLevel.ERROR);
            //}
        }
        public async Task SaveLogToFile(string timestamp, LogLevel logLvl, string logMessage)
        {
            string serial = mainForm.RruSerial?.Trim() ?? "";
            string time = DateTime.Now.ToString("ddMMyyyy");
            string directoryPath = Path.Combine(mainForm.directionPathTemplate, "logs", time);

            // Ensure the directory exists
            Directory.CreateDirectory(directoryPath);

            // Build the log file path
            string filepath = Path.Combine(directoryPath, $"{serial}_{time}.txt");

            // Use StreamWriter with 'using' to ensure proper disposal
            using (FileStream fs = new FileStream(filepath, FileMode.Append, FileAccess.Write, FileShare.Read))
            using (StreamWriter sWriter = new StreamWriter(fs, Encoding.UTF8))
            {
                string text = $"{timestamp}:\t{logLvl}\t{logMessage}";
                await sWriter.WriteLineAsync(text);
            }
        }
        private Color GetLogLevelColor(LogLevel logLevel)
        {
            switch (logLevel)
            {
                case LogLevel.ERROR:
                    return Color.Red;
                case LogLevel.WARN:
                    return Color.Yellow;
                case LogLevel.SUCCESS:
                    return Color.LimeGreen;
                case LogLevel.FAILED:
                    return Color.Red;
                case LogLevel.INFO:
                    return Color.White; //Color.FromArgb(173, 216, 230); Màu mặc định
                case LogLevel.DASH:
                    return Color.White; //Color.FromArgb(173, 216, 230); Màu mặc định
                default:
                    return Color.White; //Color.FromArgb(173, 216, 230); Màu mặc định
            }
        }
    }
}
