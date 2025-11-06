using LIMS;
using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace LIMS
{
    public partial class Form1 : Form
    {
        Database db = new Database();
        int selectedID = 0;

        PrintDocument printDoc = new PrintDocument();
        PrintPreviewDialog previewDialog = new PrintPreviewDialog();
        DataTable printData;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadData();
            cmbCondition.Items.AddRange(new string[] { "Good", "Damaged", "For Repair", "Missing" });
        }

        private void btnMaintenance_Click(object sender, EventArgs e)
        {
            Maintenance maintenanceForm = new Maintenance();
            maintenanceForm.Show();
            this.Hide();
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            // Get selected month & year from filter
            int selectedMonth = dtpFilterMonth.Value.Month;
            int selectedYear = dtpFilterMonth.Value.Year;

            string query = @"SELECT item_name, brand, quantity, unit, condition_status, location, date_acquired 
                     FROM tbl_equipment 
                     WHERE MONTH(date_acquired) = @month AND YEAR(date_acquired) = @year
                     ORDER BY item_name";

            printData = db.GetTable(query,
                new MySqlParameter("@month", selectedMonth),
                new MySqlParameter("@year", selectedYear)
            );

            if (printData.Rows.Count == 0)
            {
                MessageBox.Show($"No inventory records found for {dtpFilterMonth.Value:MMMM yyyy}.");
                return;
            }

            printDoc.PrintPage -= PrintInventoryReport; // avoid duplicate events
            printDoc.PrintPage += new PrintPageEventHandler(PrintInventoryReport);

            previewDialog.Document = printDoc;
            previewDialog.Width = 900;
            previewDialog.Height = 700;
            previewDialog.ShowDialog();

        }

        private void btnSearch_Click_1(object sender, EventArgs e)
        {
            LoadData(txtSearch.Text);
        }

        private void btnAdd_Click_1(object sender, EventArgs e)
        {
            string query = @"INSERT INTO tbl_equipment 
                (item_code, item_name, category, brand, model, serial_number, quantity, unit, condition_status, location, date_acquired, remarks)
                VALUES (@code, @name, @cat, @brand, @model, @serial, @qty, @unit, @cond, @loc, @date_acq, @rem)";

            db.Execute(query,
                new MySqlParameter("@code", txtItemCode.Text),
                new MySqlParameter("@name", txtItemName.Text),
                new MySqlParameter("@cat", txtCategory.Text),
                new MySqlParameter("@brand", txtBrand.Text),
                new MySqlParameter("@model", txtModel.Text),
                new MySqlParameter("@serial", txtSerialNumber.Text),
                new MySqlParameter("@qty", numQuantity.Value),
                new MySqlParameter("@unit", cmbUnit.Text),
                new MySqlParameter("@cond", cmbCondition.Text),
                new MySqlParameter("@loc", txtLocation.Text),
                new MySqlParameter("@date_acq", dtpDateAcquired.Value.Date),
                new MySqlParameter("@rem", txtRemarks.Text)
            );

            MessageBox.Show("Equipment added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            ClearForm();
            LoadData();
        }

        private void btnUpdate_Click_1(object sender, EventArgs e)
        {
            if (selectedID == 0)
            {
                MessageBox.Show("⚠️ Select a record first.");
                return;
            }

            string query = @"UPDATE tbl_equipment SET 
                        item_code=@code,
                        item_name=@name,
                        category=@cat,
                        brand=@brand,
                        model=@model,
                        serial_number=@serial,
                        quantity=@qty,
                        unit=@unit,
                        condition_status=@cond,
                        location=@loc,
                        date_acquired=@date_acq,
                        remarks=@rem
                     WHERE item_id=@id";

            db.Execute(query,
                new MySqlParameter("@code", txtItemCode.Text),
                new MySqlParameter("@name", txtItemName.Text),
                new MySqlParameter("@cat", txtCategory.Text),
                new MySqlParameter("@brand", txtBrand.Text),
                new MySqlParameter("@model", txtModel.Text),
                new MySqlParameter("@serial", txtSerialNumber.Text),
                new MySqlParameter("@qty", numQuantity.Value),
                new MySqlParameter("@unit", cmbUnit.Text),
                new MySqlParameter("@cond", cmbCondition.Text),
                new MySqlParameter("@loc", txtLocation.Text),
                new MySqlParameter("@date_acq", dtpDateAcquired.Value.Date),
                new MySqlParameter("@rem", txtRemarks.Text),
                new MySqlParameter("@id", selectedID)
            );

            MessageBox.Show("✅ Equipment record updated successfully!");
            ClearForm();
            LoadData();

        }

        private void btnDelete_Click_1(object sender, EventArgs e)
        {
            if (selectedID == 0)
            {
                MessageBox.Show("⚠️ Select a record first.");
                return;
            }

            if (MessageBox.Show("Delete this equipment record?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                db.Execute("DELETE FROM tbl_equipment WHERE item_id=@id",
                    new MySqlParameter("@id", selectedID));

                MessageBox.Show("🗑 Equipment record deleted!");
                ClearForm();
                LoadData();
            }
        }

        private void dgvInventory_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvInventory.Rows[e.RowIndex];
                selectedID = Convert.ToInt32(row.Cells["item_id"].Value);
                txtItemCode.Text = row.Cells["item_code"].Value.ToString();
                txtItemName.Text = row.Cells["item_name"].Value.ToString();
                txtCategory.Text = row.Cells["category"].Value.ToString();
                txtBrand.Text = row.Cells["brand"].Value.ToString();
                txtModel.Text = row.Cells["model"].Value.ToString();
                txtSerialNumber.Text = row.Cells["serial_number"].Value.ToString();
                numQuantity.Value = Convert.ToDecimal(row.Cells["quantity"].Value);
                cmbUnit.Text = row.Cells["unit"].Value.ToString();
                cmbCondition.Text = row.Cells["condition_status"].Value.ToString();
                txtLocation.Text = row.Cells["location"].Value.ToString();
                dtpDateAcquired.Value = Convert.ToDateTime(row.Cells["date_acquired"].Value);
                txtRemarks.Text = row.Cells["remarks"].Value.ToString();
            }
        }

        private void LoadData(string search = "")
        {
            string query = "SELECT * FROM tbl_equipment";
            if (!string.IsNullOrEmpty(search))
                query += " WHERE item_name LIKE @search OR category LIKE @search OR item_code LIKE @search OR brand LIKE @search";

            DataTable dt = db.GetTable(query, new MySqlParameter("@search", "%" + search + "%"));
            dgvInventory.DataSource = dt;
        }

        private void PrintInventoryReport(object sender, PrintPageEventArgs e)
        {
            Font headerFont = new Font("Baskerville Old Face", 20, FontStyle.Bold);
            Font subHeaderFont = new Font("Baskerville Old Face", 15, FontStyle.Italic);
            Font tableHeaderFont = new Font("Baskerville Old Face", 15, FontStyle.Bold);
            Font tableFont = new Font("Baskerville Old Face", 14);

            int left = 40;
            int top = 60;
            int y = top;
            int lineH = 25;

            // Header
            e.Graphics.DrawString("Laboratory Equipment Inventory", headerFont, Brushes.Black, left, y);
            y += 35;
            e.Graphics.DrawString($"Month Acquired: {dtpFilterMonth.Value:MMMM yyyy}", subHeaderFont, Brushes.Black, left, y);
            y += 25;
            e.Graphics.DrawString($"Printed on: {DateTime.Now:MMMM dd, yyyy HH:mm}", subHeaderFont, Brushes.Black, left, y);
            y += 40;

            // Table Header
            e.Graphics.DrawString("Item Name", tableHeaderFont, Brushes.Black, left, y);
            e.Graphics.DrawString("Brand", tableHeaderFont, Brushes.Black, left + 180, y);
            e.Graphics.DrawString("Qty", tableHeaderFont, Brushes.Black, left + 300, y);
            e.Graphics.DrawString("Unit", tableHeaderFont, Brushes.Black, left + 350, y);
            e.Graphics.DrawString("Condition", tableHeaderFont, Brushes.Black, left + 420, y);
            e.Graphics.DrawString("Location", tableHeaderFont, Brushes.Black, left + 550, y);
            y += lineH;
            e.Graphics.DrawLine(Pens.Black, left, y, left + 750, y);
            y += 5;

            // Rows
            foreach (DataRow row in printData.Rows)
            {
                e.Graphics.DrawString(row["item_name"].ToString(), tableFont, Brushes.Black, left, y);
                e.Graphics.DrawString(row["brand"].ToString(), tableFont, Brushes.Black, left + 180, y);
                e.Graphics.DrawString(row["quantity"].ToString(), tableFont, Brushes.Black, left + 300, y);
                e.Graphics.DrawString(row["unit"].ToString(), tableFont, Brushes.Black, left + 350, y);
                e.Graphics.DrawString(row["condition_status"].ToString(), tableFont, Brushes.Black, left + 420, y);
                e.Graphics.DrawString(row["location"].ToString(), tableFont, Brushes.Black, left + 550, y);
                y += lineH;

                // Page break
                if (y > e.MarginBounds.Bottom - lineH)
                {
                    e.HasMorePages = true;
                    return;
                }
            }

            // Footer
            y += 20;
            e.Graphics.DrawLine(Pens.Black, left, y, left + 750, y);
            y += 10;
            e.Graphics.DrawString("End of Report", subHeaderFont, Brushes.Black, left, y);
        }


        private void ClearForm()
        {
            selectedID = 0;
            txtItemCode.Clear();
            txtItemName.Clear();
            txtCategory.Clear();
            txtBrand.Clear();
            txtModel.Clear();
            txtSerialNumber.Clear();
            numQuantity.Value = 0;
            cmbUnit.SelectedIndex = -1;
            cmbCondition.SelectedIndex = -1;
            txtLocation.Clear();
            txtRemarks.Clear();
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }
    }
}
