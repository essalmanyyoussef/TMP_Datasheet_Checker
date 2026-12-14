using System;
using System.Data;
using System.Data.SqlClient;

namespace PCs_Connectivity_Monitor
{
    internal class SqlDbHelper
    {
        private readonly string _connectionString;

        public SqlDbHelper()
        {
            // 1. Get PC name
            string pcName = Environment.MachineName;

            if (pcName.Length < 4)
                throw new InvalidOperationException("PC name is too short to determine server.");

            // 2. Extract first 4 characters
            string prefix = pcName.Substring(0, 4);

            // 3. Build server name
            string serverName = prefix + "MLS001";

            // 4. Escape the '}' in the password by doubling it
            string password = "O}jo75n%iGJ9";   // <-- FIXED HERE

            // 5. Build connection string
            _connectionString =
                $"Server={serverName};Database=ET_DT;User Id=ETDTAdmin;Password={password};TrustServerCertificate=True;";
        }

        public int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null)
                    cmd.Parameters.AddRange(parameters);

                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null)
                    cmd.Parameters.AddRange(parameters);

                conn.Open();
                return cmd.ExecuteScalar();
            }
        }

        public void WriteAccessLog(string toolName)
        {
            string host = Environment.MachineName;
            string user = Environment.UserName;
            DateTime now = DateTime.Now;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Check if already exists
                string checkSql = @"SELECT COUNT(*) FROM ToolAccessLog
                            WHERE HostName = @host AND UserName = @user";

                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@host", host);
                    checkCmd.Parameters.AddWithValue("@user", user);

                    int count = (int)checkCmd.ExecuteScalar();

                    if (count == 0)
                    {
                        // First time → INSERT
                        string insertSql = @"INSERT INTO ToolAccessLog
                                    (HostName, UserName, ToolName, AccessDate, Last_Access_Date)
                                    VALUES (@host, @user, @tool, @date, @date)";

                        using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                        {
                            insertCmd.Parameters.AddWithValue("@host", host);
                            insertCmd.Parameters.AddWithValue("@user", user);
                            insertCmd.Parameters.AddWithValue("@tool", toolName);
                            insertCmd.Parameters.AddWithValue("@date", now);

                            insertCmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // Already exists → UPDATE only Last_Access_Date
                        string updateSql = @"UPDATE ToolAccessLog
                                     SET Last_Access_Date = @date
                                     WHERE HostName = @host AND UserName = @user";

                        using (SqlCommand updateCmd = new SqlCommand(updateSql, conn))
                        {
                            updateCmd.Parameters.AddWithValue("@host", host);
                            updateCmd.Parameters.AddWithValue("@user", user);
                            updateCmd.Parameters.AddWithValue("@date", now);

                            updateCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// One row per station and Windows user in ToolUsageLog, the table Harness Traceability,
        /// Clip Generator and WTR Reader write, plus one row in ToolVersionHistory when the version
        /// on that row is not the version running now.
        /// </summary>
        public void WriteUsageLog(string toolName, string toolVersion)
        {
         string host = Environment.MachineName;
         string user = Environment.UserName;
         DateTime now = DateTime.Now;

         using (SqlConnection conn = new SqlConnection(_connectionString))
         {
         conn.Open();

         string checkSql = @"SELECT LogID, ToolVersion
         FROM ToolUsageLog
         WHERE HostName = @host
         AND UserName = @user
         AND ToolName = @tool";

         using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
         {
         checkCmd.Parameters.AddWithValue("@host", host);
         checkCmd.Parameters.AddWithValue("@user", user);
         checkCmd.Parameters.AddWithValue("@tool", toolName);

         using (SqlDataReader reader = checkCmd.ExecuteReader())
         {
         if (reader.Read())
         {
         int logId = Convert.ToInt32(reader["LogID"]);
         string oldVersion = Convert.ToString(reader["ToolVersion"]) ?? "";

         reader.Close();

         // The row was written by an older build: keep the change.
         if (!string.Equals(oldVersion, toolVersion, StringComparison.OrdinalIgnoreCase))
         {
         string historySql = @"INSERT INTO ToolVersionHistory
         (HostName, UserName, ToolName, OldVersion, NewVersion, ChangeDate)
         VALUES (@host, @user, @tool, @oldVersion, @newVersion, @date)";

         using (SqlCommand historyCmd = new SqlCommand(historySql, conn))
         {
         historyCmd.Parameters.AddWithValue("@host", host);
         historyCmd.Parameters.AddWithValue("@user", user);
         historyCmd.Parameters.AddWithValue("@tool", toolName);
         historyCmd.Parameters.AddWithValue("@oldVersion", oldVersion);
         historyCmd.Parameters.AddWithValue("@newVersion", toolVersion);
         historyCmd.Parameters.AddWithValue("@date", now);

         historyCmd.ExecuteNonQuery();
         }
         }

         // Counted in the database itself, so two launches at the same moment
         // cannot lose a count.
         string updateSql = @"UPDATE ToolUsageLog
         SET LastAccessDate = @date,
         ToolVersion = @version,
         TotalLaunches = TotalLaunches + 1
         WHERE LogID = @id";

         using (SqlCommand updateCmd = new SqlCommand(updateSql, conn))
         {
         updateCmd.Parameters.AddWithValue("@date", now);
         updateCmd.Parameters.AddWithValue("@version", toolVersion);
         updateCmd.Parameters.AddWithValue("@id", logId);

         updateCmd.ExecuteNonQuery();
         }
         }
         else
         {
         reader.Close();

         string insertSql = @"INSERT INTO ToolUsageLog
         (HostName, UserName, ToolName, ToolVersion,
         FirstAccessDate, LastAccessDate, TotalLaunches)
         VALUES (@host, @user, @tool, @version, @date, @date, 1)";

         using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
         {
         insertCmd.Parameters.AddWithValue("@host", host);
         insertCmd.Parameters.AddWithValue("@user", user);
         insertCmd.Parameters.AddWithValue("@tool", toolName);
         insertCmd.Parameters.AddWithValue("@version", toolVersion);
         insertCmd.Parameters.AddWithValue("@date", now);

         insertCmd.ExecuteNonQuery();
         }
         }
         }
         }
         }
        }

        public DataTable GetDataTable(string sql, params SqlParameter[] parameters)
        {
            DataTable dt = new DataTable();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                if (parameters != null)
                    cmd.Parameters.AddRange(parameters);

                conn.Open();
                da.Fill(dt);
            }

            return dt;
        }

    }
}
