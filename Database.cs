using System.Data;
using MySql.Data.MySqlClient;

namespace LIMS
{
    internal class Database
    {
        private readonly string connString =
            "Server=localhost;Database=lab_inventory2;Uid=root;Pwd=5K541;";

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(connString);
        }

        public DataTable GetTable(string query, params MySqlParameter[] parameters)
        {
            DataTable dt = new DataTable();
            using (var conn = GetConnection())
            using (var cmd = new MySqlCommand(query, conn))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                MySqlDataAdapter da = new MySqlDataAdapter(cmd);
                da.Fill(dt);
            }
            return dt;
        }

        public int Execute(string query, params MySqlParameter[] parameters)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(query, conn))
                {
                    if (parameters != null) cmd.Parameters.AddRange(parameters);
                    return cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
