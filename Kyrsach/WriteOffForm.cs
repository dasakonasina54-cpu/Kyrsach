using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Kyrsach
{
    public partial class WriteOffForm : Form
    {
        public WriteOffForm()
        {
            InitializeComponent();
        }

        private void WriteOffForm_Load(object sender, EventArgs e)
        {
            // Заполняем ComboBox товарами
            cmbProduct.DataSource = DbManager.GetProducts(1, 1000);
            cmbProduct.DisplayMember = "name";
            cmbProduct.ValueMember = "id";

            // Заполняем причины (если не заполнили в свойствах)
            cmbReason.Items.Clear();
            cmbReason.Items.AddRange(new object[] { "Брак", "Истечение срока", "Повреждение", "Другое" });
            cmbReason.SelectedIndex = 0;
        }

        private void btnWriteOff_Click(object sender, EventArgs e)
        {
            try
            {
                int productId = Convert.ToInt32(cmbProduct.SelectedValue);
                int qty = (int)numQty.Value;
                string reason = cmbReason.Text;

                // Получаем цену товара, чтобы посчитать сумму списания
                DataTable dt = DbManager.GetProductById(productId);
                decimal price = Convert.ToDecimal(dt.Rows[0]["price"]);
                decimal totalCost = price * qty;

                // 1. Записать в БД
                DbManager.AddWriteOff(AuthForm.CurrentUserId, productId, qty, reason, totalCost);

                // 2. Обновить остаток
                DbManager.UpdateStock(productId, -qty);

                // 3. Сгенерировать Акт в Word
                WordExportForm export = new WordExportForm();
                export.GenerateWriteOffAct(productId, qty, reason, totalCost);

                MessageBox.Show("Товар списан!");
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    
    }
}
