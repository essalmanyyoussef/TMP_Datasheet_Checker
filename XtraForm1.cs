
using System;
using System.Data;
using JetDatabaseReader;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Win32;
using System.Threading.Tasks;
using DevExpress.XtraSpreadsheet.Export;

namespace PCs_Connectivity_Monitor
{

    public partial class XtraForm1 : DevExpress.XtraWaitForm.WaitForm
    {
        private Dictionary<int, Color> rowColors = new Dictionary<int, Color>();
        // The tool name and the version the log database records, and the version the window
        // title shows. One place to change them, so the three always agree.
        private const string ToolName = "TMP Datasheet Checker";
        private const string ToolVersion = "2.3.0";

        public class SerialStatus
        {
            public string SerialID { get; set; }
            public string Status { get; set; }
        }
        public XtraForm1()
        {
            InitializeComponent();

        }


        /// <summary>
        /// One entry per real failure, in a file under AppData, so a log problem can be read later
        /// without putting table or column names on the screen.
        /// </summary>
        internal static void LogProblem(string where, Exception problem)
        {
         try
         {
         string folder = Path.Combine(
         Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
         "TMP Datasheet Checker");

         Directory.CreateDirectory(folder);

         File.AppendAllText(
         Path.Combine(folder, "errors.log"),
         string.Format("{0:yyyy-MM-dd HH:mm:ss} {1} {2}{3}{4}",
         DateTime.Now,
         where,
         problem == null ? "(no exception)" : problem.GetType().Name + ": " + problem.Message,
         Environment.NewLine,
         Environment.NewLine));
         }
         catch
         {
         // a log that fails must never be the reason the app fails
         }
        }

        private void XtraForm1_Load(object sender, EventArgs e)
        {
            textBox1.Visible = false;
            this.gridView1.RowStyle += gridView1_RowStyle;
            lblHardlock.Text = "";
            SqlDbHelper db = new SqlDbHelper();
            this.Text = "SEWS-E // CET // TMP Datasheet Checker V" + ToolVersion;
            db.WriteAccessLog("TMP Datasheet Checker V" + ToolVersion);

            // The usage row and the version history are records of their own: a failure there must
            // never stop the access log, the window, or the run.
            try
            {
             db.WriteUsageLog(ToolName, ToolVersion);
            }
            catch (Exception usageError)
            {
             LogProblem("Usage log at startup", usageError);
            }

            string currentUser = Environment.UserName;

            if (currentUser.StartsWith("1"))
                BTN_Sync.Visible = true;
            else
                BTN_Sync.Visible = false;


        }

        private void simpleButton2_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }


        private IEnumerable<string> SafeSearch(string root, string pattern)
        {
            Stack<string> dirs = new Stack<string>();
            dirs.Push(root);

            while (dirs.Count > 0)
            {
                string currentDir = dirs.Pop();

                // Skip DFS system folders
                string folderName = Path.GetFileName(currentDir);
                if (folderName.Equals("DfsrPrivate", StringComparison.OrdinalIgnoreCase) ||
                    folderName.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) ||
                    folderName.Equals("$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string[] files = Array.Empty<string>();
                try
                {
                    files = Directory.GetFiles(currentDir, pattern);
                }
                catch { }

                foreach (var file in files)
                    yield return file;

                string[] subDirs = Array.Empty<string>();
                try
                {
                    subDirs = Directory.GetDirectories(currentDir);
                }
                catch { }

                foreach (var dir in subDirs)
                    dirs.Push(dir);
            }
        }
        private async void btnStart_Click(object sender, EventArgs e)
        {
            try
            {
                // Force Windows to authenticate DFS namespace using current user credentials
                System.Diagnostics.Process.Start("net.exe", @"use \\SEWS-E.com\TMPSupplierDataSheets /persistent:no");

                License_Feedback();
                pictureBox1.Visible = true;
                gridControl1.DataSource = null;

                string hostName = textBox1.Text.Trim();
                bool useRemote = !string.IsNullOrWhiteSpace(hostName);

                // Local or Remote TESTEM.INI
                string iniPath = useRemote
                    ? $@"\\{hostName}\c$\emdep-2\exec\TESTEM.INI"
                    : @"C:\emdep-2\exec\TESTEM.INI";

                string[] lines = File.ReadAllLines(iniPath);

                string mdbPathLine = Array.Find(
                    lines,
                    line => line.StartsWith("MDBPATH=", StringComparison.OrdinalIgnoreCase));

                if (mdbPathLine == null)
                {
                    MessageBox.Show("MDBPATH not found in INI file.");
                    return;
                }

                string folderPath = mdbPathLine.Substring("MDBPATH=".Length).Trim();

                // Convert "C:\..." to "\\HOST\c$\..."
                // only when working remotely and MDBPATH is not already UNC
                if (useRemote && !folderPath.StartsWith(@"\\"))
                {
                    string root = Path.GetPathRoot(folderPath); // C:\
                    string drive = root.TrimEnd('\\').TrimEnd(':').ToLower(); // c
                    string relativePath = folderPath.Substring(root.Length);

                    folderPath = $@"\\{hostName}\{drive}$\{relativePath}";
                }

                string mdbFilePath = Path.Combine(folderPath, "harness.mdb");

                if (!File.Exists(mdbFilePath))
                {
                    MessageBox.Show("Harness.mdb file not found.\r\n" + mdbFilePath);
                    return;
                }


                // DFS path (unchanged)
                string rootFolder = @"\\SEWS-E.com\TMPSupplierDataSheets";

                // Local or Remote TechnicalInfo
                string destFolder = useRemote
                    ? $@"\\{hostName}\c$\emdep-2\TechnicalInfo"
                    : @"C:\emdep-2\TechnicalInfo";

                if (!Directory.Exists(destFolder))
                {
                    Directory.CreateDirectory(destFolder);
                }

                DataTable table = new DataTable();
                table.Columns.Add("Serial ID");
                table.Columns.Add("Status");

                gridControl1.DataSource = table;

                rowColors.Clear();

                string? rowCountNote = null;

                await Task.Run(() =>
                {
                    HashSet<string> serialSet =
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    string snapshotPath = Path.Combine(Path.GetTempPath(),
                     "harness_" + Guid.NewGuid().ToString("N") + ".mdb");

                    int rowsRead = 0;

                    try
                    {
                     // Read a snapshot, not the live file: the test software writes harness.mdb
                     // while we read it, and a half-written file is not safe to read.
                     File.Copy(mdbFilePath, snapshotPath, true);
                    }
                    catch (Exception copyError)
                    {
                     throw new IOException(
                     "Could not copy harness.mdb to a local snapshot.\r\n" +
                     mdbFilePath + "\r\n" + copyError.Message, copyError);
                    }

                    try
                    {
                     using (AccessReader jetReader = AccessReader.Open(snapshotPath))
                     {
                     DataTable serialRows = jetReader.ReadTableAsStringDataTable("tblConector");

                     foreach (DataRow serialRow in serialRows.Rows)
                     {
                     rowsRead++;
                     string serial = serialRow["serialID"]?.ToString()?.Trim();

                     if (!string.IsNullOrWhiteSpace(serial))
                     {
                     serialSet.Add(serial);
                     }
                     }
                     }
                    }
                    catch (InvalidDataException readError)
                    {
                     // Keep the serials that were read and say so instead of losing the whole run.
                     rowCountNote =
                     "harness.mdb was read, but something in the file did not add up." +
                     "\r\n\r\nRows read: " + rowsRead +
                     "\r\nSerials used: " + serialSet.Count +
                     "\r\n\r\nThe serials above were used anyway. If these numbers look far apart, or if " +
                     "this happens while the test software is not running, note them down and report it." +
                     "\r\n\r\nDetails: " + readError.Message;
                    }
                    finally
                    {
                     try { File.Delete(snapshotPath); } catch { }
                    }

                    foreach (string serial in serialSet)
                    {
                        string destFile = Path.Combine(destFolder, serial + ".pdf");
                        string status;

                        try
                        {
                            var foundFiles = SafeSearch(rootFolder, serial + ".pdf")
                                .ToArray();

                            if (foundFiles.Length > 0)
                            {
                                if (!File.Exists(destFile))
                                {
                                    File.Copy(foundFiles[0], destFile, true);
                                    status = "Technical File Copied";
                                }
                                else
                                {
                                    status = "Already Exists";
                                }
                            }
                            else
                            {
                                status = "Not Found";
                            }
                        }
                        catch (Exception ex)
                        {
                            status = "Search Error: " + ex.Message;
                        }

                        this.Invoke(new Action(() =>
                        {
                            table.Rows.Add(serial, status);

                            Color color = Color.White;

                            if (status == "Technical File Copied")
                                color = Color.LightGreen;
                            else if (status == "Already Exists")
                                color = Color.LightBlue;
                            else if (status == "Not Found")
                                color = Color.LightCoral;
                            else if (status.StartsWith("Search Error"))
                                color = Color.Orange;

                            int rowHandle = table.Rows.Count - 1;

                            rowColors[rowHandle] = color;

                            gridView1.RefreshRow(rowHandle);
                        }));
                    }
                });

                if (rowCountNote != null)
                {
                 MessageBox.Show(rowCountNote, "harness.mdb check",
                 MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                gridView1.RowCellStyle += (s, ev) =>
                {
                    if (ev.Column.FieldName == "Status")
                    {
                        if (rowColors.TryGetValue(ev.RowHandle, out Color color))
                        {
                            ev.Appearance.BackColor = color;
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                pictureBox1.Visible = false;

                try
                {
                    DataTable table = (DataTable)gridControl1.DataSource;

                    // Save missing rows to SQL
                    SaveNotFoundRowsToDatabase(table);

                    // OLD: Save missing rows to CSV
                    //string exportFolder = @"\\ukhqits001\Public\Electrical Test\Tech-File Checker App";
                    //string exportPath = Path.Combine(exportFolder, "NotFoundList.csv");
                    //ExportNotFoundRowsToCsv(table, exportPath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Saving error: " + ex.Message);
                }
            }
        }
        private void ExportNotFoundRowsToCsv(DataTable table, string filePath)
        {
            var filtered = table.AsEnumerable()
                                .Where(r => r.Field<string>("Status") == "Not Found");

            if (!filtered.Any())
                return;

            bool fileExists = File.Exists(filePath);

            string hostname = Environment.MachineName;
            string user = Environment.UserName;
            string dateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            using (StreamWriter sw = new StreamWriter(filePath, append: true))
            {
                // Write header ONLY if file does not exist
                if (!fileExists)
                {
                    sw.WriteLine("Serial ID,Status,DateTime,Hostname,User");
                }

                // Append new rows
                foreach (var row in filtered)
                {
                    string serial = row["Serial ID"].ToString();
                    string status = row["Status"].ToString();

                    sw.WriteLine($"{serial},{status},{dateTime},{hostname},{user}");
                }
            }
        }


        private void gridView1_RowStyle(object sender, DevExpress.XtraGrid.Views.Grid.RowStyleEventArgs e)
        {
            if (e.RowHandle < 0) return;

            var view = sender as DevExpress.XtraGrid.Views.Grid.GridView;
            var status = view.GetRowCellValue(e.RowHandle, "Status")?.ToString();

            if (status == "Technical file copied")
                e.Appearance.BackColor = Color.LightGreen;
            else if (status == "Already exists")
                e.Appearance.BackColor = Color.LightGoldenrodYellow;
            else if (status == "Not found")
                e.Appearance.BackColor = Color.LightCoral;
        }
        private void GridRowUpdateColor(DevExpress.XtraGrid.Views.Grid.GridView view, int rowHandle, string status)
        {
            if (rowHandle < 0 || rowHandle >= view.RowCount)
                return;

            Color backColor = Color.Transparent;

            if (status == "Technical File Copied")
                backColor = Color.LightGreen;
            else if (status == "Already Exists")
                backColor = Color.LightBlue;
            else if (status == "Not Found")
                backColor = Color.LightCoral;
            else if (status.StartsWith("Search Error"))
                backColor = Color.Orange;

            view.SetRowCellValue(rowHandle, view.Columns["Status"], status);
            view.Appearance.Row.BackColor = backColor;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string targetDir = @"C:\emdep-2\exec\ExportHardlock";
            string sourceDir = @"\\SEWS-E.com\TMPSupplierDataSheets\ExportHardlock";

            string workingDir;

            try
            {
                // Step 1: Check if ExportHardlock folder exists in C:\emdep-2\exec\
                if (Directory.Exists(targetDir))
                {
                    workingDir = targetDir;
                    lblHardlock.Text = "Using existing ExportHardlock folder.";
                    lblHardlock.ForeColor = Color.Blue;
                }
                else
                {
                    // Step 2: Copy from network share if not exist
                    Directory.CreateDirectory(targetDir);

                    foreach (string dirPath in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
                    {
                        Directory.CreateDirectory(dirPath.Replace(sourceDir, targetDir));
                    }

                    foreach (string filePath in Directory.GetFiles(sourceDir, "*.*", SearchOption.AllDirectories))
                    {
                        File.Copy(filePath, filePath.Replace(sourceDir, targetDir), true);
                    }

                    workingDir = targetDir;
                    lblHardlock.Text = "Copied ExportHardlock folder from network share.";
                    lblHardlock.ForeColor = Color.Orange;
                }

                // Step 3: Run ExportHardlock.exe -n
                string exePath = Path.Combine(workingDir, "ExportHardlock.exe");
                string arguments = "-n";

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    WorkingDirectory = workingDir,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(psi))
                {
                    process.WaitForExit();
                }

                // Step 4: Find the latest CSV file by datetime
                string latestCsv = Directory.GetFiles(workingDir, "*.csv")
                                            .OrderByDescending(f => File.GetLastWriteTime(f))
                                            .FirstOrDefault();

                if (latestCsv == null)
                {
                    lblHardlock.Text = "No CSV file found.";
                    lblHardlock.ForeColor = Color.DarkRed;
                    return;
                }

                // Step 5: Search for the string in the latest file
                bool found = File.ReadLines(latestCsv)
                                 .Any(line => line.Contains("61,"));

                // Step 4: Update the label with feedback
                if (found)
                {
                    lblHardlock.Text = $"✅ Technical Info Plug-In Activated";
                    lblHardlock.ForeColor = Color.Green;
                }
                else
                {
                    lblHardlock.Text = $"❌ Technical Info Plug-In Disactivated";
                    lblHardlock.ForeColor = Color.Red;
                }
            }
            catch (Exception ex)
            {
                lblHardlock.Text = "Error: " + ex.Message;
                lblHardlock.ForeColor = Color.DarkRed;
            }
        }

        public void License_Feedback()
        {
            string targetDir = @"C:\emdep-2\exec\ExportHardlock";
            string sourceDir = @"\\SEWS-E.com\TMPSupplierDataSheets\ExportHardlock";

            string workingDir;

            try
            {
                // Step 1: Check if ExportHardlock folder exists in C:\emdep-2\exec\
                if (Directory.Exists(targetDir))
                {
                    workingDir = targetDir;
                    lblHardlock.Text = "Using existing ExportHardlock folder.";
                    lblHardlock.ForeColor = Color.Blue;
                }
                else
                {
                    // Step 2: Copy from network share if not exist
                    Directory.CreateDirectory(targetDir);

                    foreach (string dirPath in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
                    {
                        Directory.CreateDirectory(dirPath.Replace(sourceDir, targetDir));
                    }

                    foreach (string filePath in Directory.GetFiles(sourceDir, "*.*", SearchOption.AllDirectories))
                    {
                        File.Copy(filePath, filePath.Replace(sourceDir, targetDir), true);
                    }

                    workingDir = targetDir;
                    lblHardlock.Text = "Copied ExportHardlock folder from network share.";
                    lblHardlock.ForeColor = Color.Orange;
                }

                // Step 3: Run ExportHardlock.exe -n
                string exePath = Path.Combine(workingDir, "ExportHardlock.exe");
                string arguments = "-n";

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    WorkingDirectory = workingDir,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(psi))
                {
                    process.WaitForExit();
                }

                // Step 4: Find the latest CSV file by datetime
                string latestCsv = Directory.GetFiles(workingDir, "*.csv")
                                            .OrderByDescending(f => File.GetLastWriteTime(f))
                                            .FirstOrDefault();

                if (latestCsv == null)
                {
                    lblHardlock.Text = "No CSV file found.";
                    lblHardlock.ForeColor = Color.DarkRed;
                    return;
                }

                // Step 5: Search for the string in the latest file
                bool found = File.ReadLines(latestCsv)
                                 .Any(line => line.Contains("61,"));

                // Step 4: Update the label with feedback
                if (found)
                {
                    lblHardlock.Text = $"✅ Technical Info Plug-In Activated";
                    lblHardlock.ForeColor = Color.Green;
                }
                else
                {
                    lblHardlock.Text = $"❌ Technical Info Plug-In Disactivated";
                    lblHardlock.ForeColor = Color.Red;
                }
            }
            catch (Exception ex)
            {
                lblHardlock.Text = "Error: " + ex.Message;
                lblHardlock.ForeColor = Color.DarkRed;
            }
        }


        public void InsertMissingRowIfNotExists(string serialId, string status, string hostname, string username, DateTime loggedAt)
        {
            SqlDbHelper db = new SqlDbHelper();

            string checkSql = @"
        SELECT COUNT(*)
        FROM MissingDatasheetsLog
        WHERE SerialId = @SerialId
        AND Hostname = @Hostname";

            int count = Convert.ToInt32(db.ExecuteScalar(
                checkSql,
                new SqlParameter("@SerialId", serialId),
                new SqlParameter("@Hostname", hostname)
            ));

            if (count > 0)
                return; // SerialId + Hostname already exists

            string insertSql = @"
        INSERT INTO MissingDatasheetsLog
        (
            SerialId,
            Status,
            Hostname,
            Username,
            LoggedAt
        )
        VALUES
        (
            @SerialId,
            @Status,
            @Hostname,
            @Username,
            @LoggedAt
        )";

            db.ExecuteNonQuery(
                insertSql,
                new SqlParameter("@SerialId", serialId),
                new SqlParameter("@Status", status),
                new SqlParameter("@Hostname", hostname),
                new SqlParameter("@Username", username),
                new SqlParameter("@LoggedAt", loggedAt)
            );
        }

        private void SaveNotFoundRowsToDatabase(DataTable table)
        {
            if (table == null || table.Rows.Count == 0)
                return;

            string hostname;
            if(textBox1.Text=="")
            {
                hostname = Environment.MachineName;
            }
            else
            {
                hostname = textBox1.Text.ToUpper();
            }
                string user = Environment.UserName;
            DateTime now = DateTime.Now;

            foreach (DataRow row in table.Rows)
            {
                string serial = row["Serial ID"]?.ToString()?.Trim();
                string status = row["Status"]?.ToString()?.Trim();

                if (string.IsNullOrWhiteSpace(serial))
                    continue;

                // Ignore Already Exists
                if (status == "Already Exists")
                    continue;

                // Convert Technical File Copied => Found
                if (status == "Technical File Copied")
                    status = "Found";

                // Save only Found or Not Found
                if (status != "Found" && status != "Not Found")
                    continue;

                InsertMissingRowIfNotExists(
                    serial,
                    status,
                    hostname,
                    user,
                    now);
            }
        }

        private async void BTN_Sync_Click(object sender, EventArgs e)
        {
            try
            {
                pictureBox1.Visible = true;
                BTN_Sync.Enabled = false;

                await DistributeMissingDatasheetsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                BTN_Sync.Enabled = true;
                pictureBox1.Visible = false;
            }
        }

        private async Task DistributeMissingDatasheetsAsync()
        {
            SqlDbHelper db = new SqlDbHelper();

            DataTable pendingRows = await Task.Run(() =>
                db.GetDataTable(@"
            SELECT
                ID,
                SerialId,
                Hostname
            FROM MissingDatasheetsLog
            WHERE Status = 'Not Found'
               OR Status LIKE 'Failed%'
            ORDER BY LoggedAt"));

            if (pendingRows.Rows.Count == 0)
            {
                MessageBox.Show(
                    "No pending datasheets found.",
                    "Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            DataTable resultTable = new DataTable();

            resultTable.Columns.Add("Serial ID");
            resultTable.Columns.Add("Hostname");
            resultTable.Columns.Add("Result");

            int placedCount = 0;
            int failedCount = 0;

            await Task.Run(() =>
            {
                foreach (DataRow row in pendingRows.Rows)
                {
                    int id = Convert.ToInt32(row["ID"]);

                    string serialId =
                        row["SerialId"]?.ToString()?.Trim();

                    string hostname =
                        row["Hostname"]?.ToString()?.Trim();

                    string result;

                    try
                    {
                        // Find source PDF anywhere in repository

                        var foundFiles = SafeSearch(
                                @"\\SEWS-E.com\TMPSupplierDataSheets",
                                serialId + ".pdf")
                            .ToArray();

                        if (foundFiles.Length == 0)
                        {
                            result = "Not Found";
                        }
                        else
                        {
                            string sourceFile = foundFiles[0];

                            string destinationFolder =
                                $@"\\{hostname}\c$\emdep-2\TechnicalInfo";

                            string destinationFile =
                                Path.Combine(
                                    destinationFolder,
                                    serialId + ".pdf");

                            if (!Directory.Exists(destinationFolder))
                            {
                                result = "Failed (Host Unreachable)";
                            }
                            else
                            {
                                if (!File.Exists(destinationFile))
                                {
                                    File.Copy(
                                        sourceFile,
                                        destinationFile,
                                        true);
                                }

                                result = "Placed";
                            }
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        result = "Failed (Access Denied)";
                    }
                    catch (IOException)
                    {
                        result = "Failed (Network Error)";
                    }
                    catch
                    {
                        result = "Failed (Unexpected Error)";
                    }

                    db.ExecuteNonQuery(@"
                UPDATE MissingDatasheetsLog
                SET
                    Status = @Status,
                    LoggedAt = GETDATE()
                WHERE ID = @ID",
                        new SqlParameter("@Status", result),
                        new SqlParameter("@ID", id));

                    lock (resultTable)
                    {
                        resultTable.Rows.Add(
                            serialId,
                            hostname,
                            result);
                    }

                    if (result == "Placed")
                        placedCount++;
                    else if (result.StartsWith("Failed"))
                        failedCount++;
                }
            });

            gridControl1.DataSource = resultTable;

            gridView1.RowCellStyle -= GridView1_DistributionRowCellStyle;
            gridView1.RowCellStyle += GridView1_DistributionRowCellStyle;

            MessageBox.Show(
                $"Processed : {resultTable.Rows.Count}\n" +
                $"Placed : {placedCount}\n" +
                $"Failed : {failedCount}",
                "Distribution Summary",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        private void GridView1_DistributionRowCellStyle(
            object sender,
            DevExpress.XtraGrid.Views.Grid.RowCellStyleEventArgs e)
        {
            if (e.Column.FieldName != "Result")
                return;

            string result =
                gridView1.GetRowCellValue(
                    e.RowHandle,
                    "Result")?.ToString();

            if (string.IsNullOrEmpty(result))
                return;

            if (result == "Placed")
            {
                e.Appearance.BackColor = Color.LightGreen;
            }
            else if (result.Contains("Host Unreachable"))
            {
                e.Appearance.BackColor = Color.LightSalmon;
            }
            else if (result.Contains("Access Denied"))
            {
                e.Appearance.BackColor = Color.Orange;
            }
            else if (result.StartsWith("Failed"))
            {
                e.Appearance.BackColor = Color.LightCoral;
            }
            else if (result.StartsWith("Not Found"))
            {
                e.Appearance.BackColor = Color.LightCoral;
            }
        }
    }
}
