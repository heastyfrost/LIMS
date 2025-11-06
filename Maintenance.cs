using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace LIMS
{
    public partial class Maintenance : Form
    {
        Database db = new Database();
        int selectedID = 0;

        PrintDocument printDoc = new PrintDocument();
        PrintPreviewDialog previewDialog = new PrintPreviewDialog();
        DataTable printData = new DataTable();


        public Maintenance()
        {
            InitializeComponent();
        }

        private void Maintenance_Load(object sender, EventArgs e)
        {
            LoadEquipment();
            LoadData();

            // Ensure Status dropdown has the proper values
            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(new string[] { "Pending", "Ongoing", "Completed" });
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Form1 inventoryForm = new Form1();
            inventoryForm.Show();
            this.Hide();
        }

        // ========================= ADD RECORD =========================
        private void btnAdd_Click_1(object sender, EventArgs e)
        {
            if (cmbItem.SelectedIndex == -1 || string.IsNullOrWhiteSpace(cmbStatus.Text))
            {
                MessageBox.Show("⚠️ Please fill in all required fields.");
                return;
            }

            string query = @"INSERT INTO tbl_maintenance
                (item_id, item_name, maintenance_date, next_maintenance, status, description, performed_by)
                VALUES (@id, @name, @date, @next, @status, @desc, @by)";

            db.Execute(query,
                new MySqlParameter("@id", cmbItem.SelectedValue),
                new MySqlParameter("@name", cmbItem.Text),
                new MySqlParameter("@date", dtMaintenanceDate.Value),
                new MySqlParameter("@next", dtpFilterMonth.Value),
                new MySqlParameter("@status", cmbStatus.Text),
                new MySqlParameter("@desc", txtDescription.Text),
                new MySqlParameter("@by", txtPerformedBy.Text)
            );

            MessageBox.Show("✅ Maintenance record added successfully!");
            ClearForm();
            LoadData();
        }

        // ========================= UPDATE RECORD =========================
        private void btnUpdate_Click_1(object sender, EventArgs e)
        {
            if (selectedID == 0)
            {
                MessageBox.Show("⚠️ Select a record first to update.");
                return;
            }

            string query = @"UPDATE tbl_maintenance SET
                item_id=@id, item_name=@name, maintenance_date=@date,
                next_maintenance=@next, status=@status, description=@desc, performed_by=@by
                WHERE maintenance_id=@mid";

            db.Execute(query,
                new MySqlParameter("@id", cmbItem.SelectedValue),
                new MySqlParameter("@name", cmbItem.Text),
                new MySqlParameter("@date", dtMaintenanceDate.Value),
                new MySqlParameter("@next", dtpFilterMonth.Value),
                new MySqlParameter("@status", cmbStatus.Text),
                new MySqlParameter("@desc", txtDescription.Text),
                new MySqlParameter("@by", txtPerformedBy.Text),
                new MySqlParameter("@mid", selectedID)
            );

            MessageBox.Show("✅ Record updated successfully!");
            ClearForm();
            LoadData();
        }

        // ========================= DELETE RECORD =========================
        private void btnDelete_Click_1(object sender, EventArgs e)
        {
            if (selectedID == 0)
            {
                MessageBox.Show("⚠️ Select a record first to delete.");
                return;
            }

            if (MessageBox.Show("Delete this maintenance record?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                db.Execute("DELETE FROM tbl_maintenance WHERE maintenance_id=@mid",
                    new MySqlParameter("@mid", selectedID));
                MessageBox.Show("🗑 Record deleted!");
                ClearForm();
                LoadData();
            }
        }

        // ========================= SEARCH FUNCTION =========================
        private void btnSearch_Click_1(object sender, EventArgs e)
        {
            string search = txtSearch.Text.Trim();

            if (string.IsNullOrEmpty(search))
            {
                LoadData();
                return;
            }

            int monthNumber = GetMonthNumber(search);
            string query = @"SELECT * FROM tbl_maintenance WHERE item_name LIKE @search";
            List<MySqlParameter> parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@search", "%" + search + "%")
            };

            if (monthNumber > 0)
            {
                query += " OR MONTH(maintenance_date) = @month";
                parameters.Add(new MySqlParameter("@month", monthNumber));
            }

            DataTable dt = db.GetTable(query, parameters.ToArray());
            dgvMaintenance.DataSource = dt;
        }

        // ========================= LOAD EQUIPMENT COMBO =========================
        private void LoadEquipment()
        {
            DataTable dt = db.GetTable("SELECT item_id, item_name FROM tbl_equipment");
            cmbItem.DataSource = dt;
            cmbItem.DisplayMember = "item_name";
            cmbItem.ValueMember = "item_id";
        }

        // ========================= LOAD MAINTENANCE RECORDS =========================
        private void LoadData(string search = "")
        {
            string query = "SELECT * FROM tbl_maintenance";
            DataTable dt;

            if (!string.IsNullOrEmpty(search))
            {
                int monthNum = GetMonthNumber(search);
                if (monthNum > 0)
                {
                    query += " WHERE MONTH(maintenance_date) = @month";
                    dt = db.GetTable(query, new MySqlParameter("@month", monthNum));
                }
                else
                {
                    query += " WHERE item_name LIKE @search";
                    dt = db.GetTable(query, new MySqlParameter("@search", "%" + search + "%"));
                }
            }
            else
            {
                dt = db.GetTable(query);
            }

            dgvMaintenance.DataSource = dt;
            dgvMaintenance.ClearSelection();
        }

        // ========================= ROW CLICK TO SELECT RECORD =========================
        private void dgvMaintenance_CellContentClick_1(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvMaintenance.Rows[e.RowIndex].Cells["maintenance_id"].Value != null)
            {
                DataGridViewRow row = dgvMaintenance.Rows[e.RowIndex];

                selectedID = Convert.ToInt32(row.Cells["maintenance_id"].Value);
                cmbItem.Text = row.Cells["item_name"].Value?.ToString() ?? "";
                dtMaintenanceDate.Value = Convert.ToDateTime(row.Cells["maintenance_date"].Value ?? DateTime.Now);
                dtpFilterMonth.Value = Convert.ToDateTime(row.Cells["next_maintenance"].Value ?? DateTime.Now);
                cmbStatus.Text = row.Cells["status"].Value?.ToString() ?? "";
                txtDescription.Text = row.Cells["description"].Value?.ToString() ?? "";
                txtPerformedBy.Text = row.Cells["performed_by"].Value?.ToString() ?? "";
            }
        }

        // ========================= PRINT REPORT =========================
        private void btnPrint_Click_1(object sender, EventArgs e)
        {
            // Get selected month from dtpFilterMonth
            int selectedMonth = dtpFilterMonth.Value.Month;
            int selectedYear = dtpFilterMonth.Value.Year;

            string query = @"SELECT * FROM tbl_maintenance 
                     WHERE MONTH(maintenance_date)=@month AND YEAR(maintenance_date)=@year";
            printData = db.GetTable(query,
                new MySqlParameter("@month", selectedMonth),
                new MySqlParameter("@year", selectedYear));

            if (printData.Rows.Count == 0)
            {
                MessageBox.Show("No maintenance logs found for the selected month.");
                return;
            }

            printDoc.PrintPage -= PrintMaintenanceReport; // prevent duplicate handlers
            printDoc.PrintPage += PrintMaintenanceReport;
            previewDialog.Document = printDoc;
            previewDialog.Width = 900;
            previewDialog.Height = 700;
            previewDialog.ShowDialog();
        }

        private void PrintMaintenanceReport(object sender, PrintPageEventArgs e)
        {
            Font headerFont = new Font("Baskerville Old Face", 20, FontStyle.Bold);
            Font subHeaderFont = new Font("Baskerville Old Face", 15, FontStyle.Italic);
            Font tableHeaderFont = new Font("Baskerville Old Face", 14, FontStyle.Bold);
            Font tableFont = new Font("Baskerville Old Face", 12);

            int leftMargin = 50;
            int y = 80;
            int lineHeight = 25;

            // Header
            e.Graphics.DrawString("Laboratory Maintenance Monthly Log", headerFont, Brushes.Black, leftMargin, y);
            y += 30;
            e.Graphics.DrawString($"Month: {dtpFilterMonth.Value:MMMM yyyy}", subHeaderFont, Brushes.Black, leftMargin, y);
            y += 20;
            e.Graphics.DrawString($"Printed on: {DateTime.Now:MMMM dd, yyyy HH:mm}", subHeaderFont, Brushes.Black, leftMargin, y);
            y += 40;

            // Table header
            e.Graphics.DrawString("Item", tableHeaderFont, Brushes.Black, leftMargin, y);
            e.Graphics.DrawString("Date", tableHeaderFont, Brushes.Black, leftMargin + 150, y);
            e.Graphics.DrawString("Next", tableHeaderFont, Brushes.Black, leftMargin + 270, y);
            e.Graphics.DrawString("Status", tableHeaderFont, Brushes.Black, leftMargin + 390, y);
            e.Graphics.DrawString("By", tableHeaderFont, Brushes.Black, leftMargin + 520, y);
            y += lineHeight;
            e.Graphics.DrawLine(Pens.Black, leftMargin, y, leftMargin + 700, y);
            y += 5;

            // Table rows
            foreach (DataRow row in printData.Rows)
            {
                e.Graphics.DrawString(row["item_name"].ToString(), tableFont, Brushes.Black, leftMargin, y);
                e.Graphics.DrawString(Convert.ToDateTime(row["maintenance_date"]).ToShortDateString(), tableFont, Brushes.Black, leftMargin + 150, y);
                e.Graphics.DrawString(Convert.ToDateTime(row["next_maintenance"]).ToShortDateString(), tableFont, Brushes.Black, leftMargin + 270, y);
                e.Graphics.DrawString(row["status"].ToString(), tableFont, Brushes.Black, leftMargin + 390, y);
                e.Graphics.DrawString(row["performed_by"].ToString(), tableFont, Brushes.Black, leftMargin + 520, y);
                y += lineHeight;

                // Page break
                if (y > e.MarginBounds.Bottom - 50)
                {
                    e.HasMorePages = true;
                    return;
                }
            }

            // Footer
            y += 20;
            e.Graphics.DrawLine(Pens.Black, leftMargin, y, leftMargin + 700, y);
            y += 10;
            e.Graphics.DrawString("End of Report", subHeaderFont, Brushes.Black, leftMargin, y);
        }

        // ========================= HELPERS =========================
        private int GetMonthNumber(string monthName)
        {
            try
            {
                DateTime date = DateTime.ParseExact(monthName, "MMMM",
                    System.Globalization.CultureInfo.InvariantCulture);
                return date.Month;
            }
            catch
            {
                return 0;
            }
        }

        private void ClearForm()
        {
            selectedID = 0;
            cmbItem.SelectedIndex = -1;
            cmbStatus.SelectedIndex = -1;
            txtDescription.Clear();
            txtPerformedBy.Clear();
            dtMaintenanceDate.Value = DateTime.Now;
            dtpFilterMonth.Value = DateTime.Now.AddMonths(1);
        }

        private void label5_Click(object sender, EventArgs e)
        {

        }
    }
}
