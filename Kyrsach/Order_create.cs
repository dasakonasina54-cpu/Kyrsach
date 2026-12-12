using Kyrsach;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using Xceed.Document.NET;
using Image = System.Drawing.Image;

namespace Kyrsach
{
    /// <summary>
    /// Форма "Оформление заказа". Предназначена для формирования корзины, 
    /// расчета итоговой суммы (со скидкой) и сохранения заказа в БД.
    /// Доступна Продавцу и Администратору.
    /// </summary>
    public partial class Order_create : Form
    {
        // Таблица для хранения корзины (товары, добавленные в заказ)
        private DataTable cartTable; 

        public Order_create()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Загрузка формы. Создание корзины, настройка таблиц и загрузка товаров.
        /// </summary>
        private void Order_create_Load(object sender, EventArgs e)
        {
            // 1. СНАЧАЛА создаем корзину и настраиваем таблицу
            cartTable = new DataTable();
            cartTable.Columns.Add("product_id", typeof(int));
            cartTable.Columns.Add("name", typeof(string));
            cartTable.Columns.Add("quantity", typeof(int));
            cartTable.Columns.Add("price", typeof(decimal));
            cartTable.Columns.Add("total", typeof(decimal));

            dgvItems.DataSource = cartTable;
            dgvItems.Columns["product_id"].Visible = false;
            dgvItems.Columns["name"].HeaderText = "Товар";
            dgvItems.Columns["quantity"].HeaderText = "Кол-во";
            dgvItems.Columns["price"].HeaderText = "Цена";
            dgvItems.Columns["total"].HeaderText = "Сумма";

            // 2. ТЕПЕРЬ заполняем ComboBox'ы
            try
            {
                cmbCategoryFilter.DataSource = DbManager.GetReferenceData("categories", "name");
                cmbCategoryFilter.DisplayMember = "name"; cmbCategoryFilter.ValueMember = "categ_id";
                cmbCategoryFilter.SelectedIndex = -1;

                cmbSortBy.Items.Clear();
                cmbSortBy.Items.AddRange(new object[] { "По имени", "По цене" });
                cmbSortBy.SelectedIndex = 0;

                cmbSortOrder.Items.Clear();
                cmbSortOrder.Items.AddRange(new object[] { "По возрастанию", "По убыванию" });
                cmbSortOrder.SelectedIndex = 0;

            }
            catch { }

            // 3. Загружаем товары
            LoadProducts();

            // 4. Сразу пересчитываем сумму (чтобы обнулить поля на старте)
            UpdateTotalSum();

        }

        /// <summary>
        /// Метод фильтрации и сортировки таблицы товаров (левая таблица).
        /// </summary>
        private void ApplyFilters()
        {
            if (dgvProducts.DataSource == null) return;
            DataTable dt = (DataTable)dgvProducts.DataSource;
            DataView dv = dt.DefaultView;

            string filter = "";

            // Поиск по названию
            if (!string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                filter += $"name LIKE '%{txtSearch.Text.Trim()}%'";
            }

            // Фильтр по категории
            if (cmbCategoryFilter.SelectedIndex != -1 && cmbCategoryFilter.SelectedValue != null)
            {
                if (filter != "") filter += " AND ";
                filter += $"category_id = {cmbCategoryFilter.SelectedValue}";
            }

            dv.RowFilter = filter;

            // Сортировка
            string col = cmbSortBy.SelectedItem.ToString() == "По имени" ? "name" : "price";
            string dir = cmbSortOrder.SelectedItem.ToString() == "По возрастанию" ? "ASC" : "DESC";
            dv.Sort = $"{col} {dir}";

        }

        /// <summary>
        /// Загрузка товаров в таблицу dgvProducts.
        /// </summary>
        private void LoadProducts()
        {
            dgvProducts.DataSource = DbManager.GetProducts(1, 1000);

            // Скрываем лишние колонки
            if (dgvProducts.Columns["id"] != null) dgvProducts.Columns["id"].Visible = false;
            if (dgvProducts.Columns["image_path"] != null) dgvProducts.Columns["image_path"].Visible = false; // Скрываем путь
            if (dgvProducts.Columns["category_id"] != null) dgvProducts.Columns["category_id"].Visible = false;

            // Настраиваем показ картинки
            dgvProducts.SelectionChanged -= DgvProducts_SelectionChanged;
            dgvProducts.SelectionChanged += DgvProducts_SelectionChanged;
        }

        /// <summary>
        /// Показ картинки выбранного товара в PictureBox.
        /// </summary>
        private void DgvProducts_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvProducts.SelectedRows.Count > 0 && pictureBox1 != null)
            {
                // Получаем путь к картинке из скрытой колонки
                object cellValue = dgvProducts.SelectedRows[0].Cells["image_path"].Value;

                if (cellValue != null && cellValue != DBNull.Value && !string.IsNullOrEmpty(cellValue.ToString()))
                {
                    string path = cellValue.ToString();
                    string fullPath = Path.Combine(Application.StartupPath, path);

                    if (File.Exists(fullPath))
                        pictureBox1.Image = Image.FromFile(fullPath);
                    else
                        pictureBox1.Image = null;
                }
                else
                {
                    pictureBox1.Image = null;
                }
            }
        }

        /// <summary>
        /// Кнопка "Отмена". Закрывает форму.
        /// </summary>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// Кнопка "Сброс". Очищает поля, фильтры и корзину.
        /// </summary>
        private void btnResetFilter_Click(object sender, EventArgs e)
        {
            txtCustomerName.Text = "";
            txtCustomerPhone.Text = "";
            txtSearch.Text = ""; // Очищаем поиск
            cmbCategoryFilter.SelectedIndex = -1; // Сбрасываем категорию
            cmbSortBy.SelectedIndex = 0; // Сбрасываем сортировку
            cmbSortOrder.SelectedIndex = 0; // Сбрасываем порядок

            if (numericUpDownQty != null) numericUpDownQty.Text = "1";

            cartTable.Clear();
            UpdateTotalSum();
            if (pictureBox1 != null) pictureBox1.Image = null;

            ApplyFilters(); // Применяем фильтр (сбрасываем таблицу)

        }

        /// <summary>
        /// Кнопка "Добавить в заказ". Добавляет выбранный товар в корзину.
        /// </summary>
        private void button1_Click(object sender, EventArgs e)
        {
            if (dgvProducts.SelectedRows.Count == 0) { MessageBox.Show("Выберите товар!"); return; }

            DataGridViewRow row = dgvProducts.SelectedRows[0];
            int productId = Convert.ToInt32(row.Cells["id"].Value);
            string name = row.Cells["name"].Value.ToString();
            decimal price = Convert.ToDecimal(row.Cells["price"].Value);

            // ИСПРАВЛЕНО: Берем текст из domainUpDown1, а не индекс
            int qty = 1;
            if (int.TryParse(numericUpDownQty.Text, out int parsedQty) && parsedQty > 0)
            {
                qty = parsedQty;
            }

            foreach (DataRow r in cartTable.Rows)
            {
                if ((int)r["product_id"] == productId)
                {
                    r["quantity"] = (int)r["quantity"] + qty;
                    r["total"] = (int)r["quantity"] * price;
                    UpdateTotalSum();
                    return;
                }
            }
            cartTable.Rows.Add(productId, name, qty, price, qty * price);
            UpdateTotalSum();
        }

        /// <summary>
        /// Пересчет итоговой суммы С УЧЕТОМ СКИДКИ (10% только по пятницам).
        /// </summary>
        private void UpdateTotalSum()
        {
            // 1. Считаем сумму без скидки
            decimal subTotal = 0;
            foreach (DataRow r in cartTable.Rows)
                subTotal += (decimal)r["total"];

            // 2. Получаем процент скидки из ComboBox
            decimal discountPercent = 0;
            if (DateTime.Now.DayOfWeek == DayOfWeek.Friday)
            {
                discountPercent = 10;
            }
            else
            {
                discountPercent = 0;
            }

            // 3. Считаем сумму скидки в рублях
            decimal discountAmount = subTotal * (discountPercent / 100);

            // 4. Считаем итог
            decimal finalTotal = subTotal - discountAmount;

            // 5. Выводим на экран
            // Если у вас Label для скидки называется lblDiscountAmount (на скриншоте "Скидка:")
            lblDiscountAmount.Text = $"Скидка: {discountAmount:C}";

            // Если у вас Label для итога называется lblTotal (на скриншоте "94 500,00 ₽")
            lblTotal.Text = $"{finalTotal:C}";
        }

        /// <summary>
        /// Кнопка "Удалить позицию". Удаляет выбранную строку из корзины.
        /// </summary>
        private void btnRemoveItem_Click(object sender, EventArgs e)
        {
            if (dgvItems.SelectedRows.Count > 0)
            {
                dgvItems.Rows.RemoveAt(dgvItems.SelectedRows[0].Index);
                UpdateTotalSum();
            }
            else
            {
                MessageBox.Show("Выберите позицию в составе заказа для удаления!");
            }

        }

        /// <summary>
        /// Кнопка "Создать заказ". Сохраняет чек и позиции заказа в БД, 
        /// после чего формирует Word-документ.
        /// </summary>
        private void btnCreateReceipt_Click(object sender, EventArgs e)
        {
            if (cartTable.Rows.Count == 0) { MessageBox.Show("Корзина пуста!"); return; }
            if (string.IsNullOrWhiteSpace(txtCustomerName.Text)) { MessageBox.Show("Введите имя клиента!"); return; }

            try
            {

                int sellerId = AuthForm.CurrentUserId;

                // 1. Считаем сумму без скидки
                decimal subTotal = 0;
                foreach (DataRow r in cartTable.Rows)
                    subTotal += (decimal)r["total"];

                // 2. Определяем процент скидки (только по пятницам 10%, в остальные дни 0%)
                decimal actualDiscount = 0;
                if (DateTime.Now.DayOfWeek == DayOfWeek.Friday)
                {
                    actualDiscount = 10;
                }
                else
                {
                    actualDiscount = 0;
                }

                // 3. Считаем итоговую сумму к оплате
                decimal totalAmount = subTotal - (subTotal * (actualDiscount / 100));

                using (MySqlConnection conn = new MySqlConnection(DbManager.connStr))
                {
                    conn.Open();
                    MySqlTransaction transaction = conn.BeginTransaction();
                    try
                    {
                        // Сохраняем чек с итоговой суммой (со скидкой)
                        string sqlReceipt = "INSERT INTO receipts (total_amount, seller_id, customer_name, customer_phone) VALUES (@total, @seller, @name, @phone); SELECT LAST_INSERT_ID();";
                        MySqlCommand cmdReceipt = new MySqlCommand(sqlReceipt, conn, transaction);
                        cmdReceipt.Parameters.AddWithValue("@total", totalAmount);
                        cmdReceipt.Parameters.AddWithValue("@seller", sellerId);
                        cmdReceipt.Parameters.AddWithValue("@name", txtCustomerName.Text);
                        cmdReceipt.Parameters.AddWithValue("@phone", txtCustomerPhone.Text);

                        // Получаем ID только что созданного чека
                        int receiptId = Convert.ToInt32(cmdReceipt.ExecuteScalar());

                        // Сохраняем позиции заказа
                        foreach (DataRow r in cartTable.Rows)
                        {
                            string sqlItem = "INSERT INTO receipt_items (receipt_id, product_id, quantity, price_per_unit) VALUES (@rid, @pid, @qty, @price)";
                            MySqlCommand cmdItem = new MySqlCommand(sqlItem, conn, transaction);
                            cmdItem.Parameters.AddWithValue("@rid", receiptId);
                            cmdItem.Parameters.AddWithValue("@pid", r["product_id"]);
                            cmdItem.Parameters.AddWithValue("@qty", r["quantity"]);
                            cmdItem.Parameters.AddWithValue("@price", r["price"]);
                            cmdItem.ExecuteNonQuery();
                        }

                        transaction.Commit();

                        // ВЫЗОВ WORD-ЧЕКА (Вставьте эти три строки)
                        WordExportForm exportForm = new WordExportForm();
                        exportForm.GenerateReceipt(receiptId, cartTable, totalAmount, actualDiscount, AuthForm.CurrentUserName);

                        MessageBox.Show($"Заказ успешно создан!\nИтоговая сумма со скидкой {actualDiscount}%: {totalAmount:C}", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new Exception("Ошибка при сохранении: " + ex.Message);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        // --- Обработчики фильтров ---
        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void cmbSortOrder_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void cmbCategoryFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void cmbSortBy_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void lblTotalAmount_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {

        }

        /// <summary>
        /// Автоматическая заглавная буква в ФИО клиента.
        /// </summary>
        private void txtCustomerName_TextChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtCustomerName.Text)) return;
            int pos = txtCustomerName.SelectionStart;
            txtCustomerName.Text = char.ToUpper(txtCustomerName.Text[0]) + txtCustomerName.Text.Substring(1);
            txtCustomerName.SelectionStart = pos;
        }


        /// <summary>
        /// Валидация телефона клиента (только цифры).
        /// </summary>
        private void txtCustomerPhone_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true;
        }

    }
}
