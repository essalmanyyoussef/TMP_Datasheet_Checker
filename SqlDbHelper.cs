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
                                     SET ToolName = @tool,
                                     Last_Access_Date = @date
                                     WHERE HostName = @host AND UserName = @user";

                        using (SqlCommand updateCmd = new SqlCommand(updateSql, conn))
                        {
                            updateCmd.Parameters.AddWithValue("@host", host);
                            updateCmd.Parameters.AddWithValue("@user", user);
                            updateCmd.Parameters.AddWithValue("@tool", toolName);
                            updateCmd.Parameters.AddWithValue("@date", now);

                            updateCmd.ExecuteNonQuery();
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
