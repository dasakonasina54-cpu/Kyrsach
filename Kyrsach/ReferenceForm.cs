using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Kyrsach
{
    /// <summary>
    /// Форма "Справочники". Предназначена для управления справочными данными:
    /// Страны, Материалы, Категории, Цвета, Шаблоны.
    /// Доступна Администратору и Товароведу.
    /// </summary>

    public partial class ReferenceForm : Form
    {
        private TabPage currentTab;

        public ReferenceForm()
        {
            InitializeComponent();
            this.KeyPreview = true; // Чтобы ловить нажатие Enter
            this.KeyDown += ReferenceForm_KeyDown;
        }

        /// <summary>
        /// Загрузка формы. Настройка таблиц и подписка на клики по строкам.
        /// </summary>
        private void ReferenceForm_Load(object sender, EventArgs e)
        {
            LoadDataForTab(tpCountry);
            tabControl.SelectedIndexChanged += TabControl_SelectedIndexChanged;

            // ПРИ КЛИКЕ НА СТРОКУ - ПОДСТАВЛЯЕМ ТЕКСТ В ПОЛЯ ВНИЗУ
            dgvCountry.CellClick += (s, ev) => { if (ev.RowIndex >= 0) txtCountryName.Text = dgvCountry.Rows[ev.RowIndex].Cells["name"].Value.ToString(); };
            dataGridView1.CellClick += (s, ev) => { if (ev.RowIndex >= 0) textBox1.Text = dataGridView1.Rows[ev.RowIndex].Cells["name"].Value.ToString(); };

            // Для категорий (Название и Описание)
            dataGridView2.CellClick += (s, ev) =>
            {
                if (ev.RowIndex >= 0)
                {
                    textBox3.Text = dataGridView2.Rows[ev.RowIndex].Cells["name"].Value.ToString();
                    if (dataGridView2.Columns["descript"] != null)
                        textBox4.Text = dataGridView2.Rows[ev.RowIndex].Cells["descript"].Value?.ToString();
                }
            };

            // Для цветов
            dataGridView3.CellClick += (s, ev) => { if (ev.RowIndex >= 0) textBox2.Text = dataGridView3.Rows[ev.RowIndex].Cells["name"].Value.ToString(); };

            // Для шаблонов
            dataGridView4.CellClick += (s, ev) => { if (ev.RowIndex >= 0) textBox5.Text = dataGridView4.Rows[ev.RowIndex].Cells["name"].Value.ToString(); };
        }

        /// <summary>
        /// Событие переключения вкладки. Загружает данные для выбранной вкладки.
        /// </summary>
        private void TabControl_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadDataForTab(tabControl.SelectedTab);
        }

        /// <summary>
        /// Загрузка данных для конкретной вкладки.
        /// </summary>
        private void LoadDataForTab(TabPage tab)
        {
            currentTab = tab;
            try
            {
                // Очищаем поля поиска при переключении вкладки
                if (tab == tpCountry) { txtCountryName.Text = ""; dgvCountry.DataSource = DbManager.GetReferenceData("countries", "name"); }
                else if (tab == tpMaterial) { textBox1.Text = ""; dataGridView1.DataSource = DbManager.GetReferenceData("material", "name"); }
                else if (tab == tpCategory) { textBox3.Text = ""; textBox2.Text = ""; dataGridView2.DataSource = DbManager.GetReferenceData("categories", "name"); }
                else if (tab == tpColor) { textBox4.Text = ""; dataGridView3.DataSource = DbManager.GetReferenceData("colors", "name"); }
                else if (tab == tpPattern) { textBox5.Text = ""; dataGridView4.DataSource = DbManager.GetReferenceData("patterns", "name"); }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        /// <summary>
        /// Обработка нажатия Enter. Вызывает метод "Изменить" для текущей вкладки.
        /// </summary>
        private void ReferenceForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (currentTab == tpCountry) button15_Click(null, null);
                else if (currentTab == tpMaterial) button5_Click(null, null);
                else if (currentTab == tpCategory) button8_Click(null, null);
                else if (currentTab == tpColor) button11_Click(null, null);
                else if (currentTab == tpPattern) button14_Click(null, null);
                e.SuppressKeyPress = true;
            }
        }

        /// <summary>
        /// Условное форматирование строк (чередование цветов, выделение пустых значений).
        /// </summary>
        private void ApplyConditionalFormatting(DataGridView dgv)
        {
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Cells["name"] != null &&
                    (row.Cells["name"].Value == DBNull.Value ||
                     string.IsNullOrEmpty(row.Cells["name"].Value.ToString())))
                {
                    row.DefaultCellStyle.BackColor = Color.LightGray;
                    row.DefaultCellStyle.ForeColor = Color.DarkGray;
                }
                else
                {
                    if (row.Index % 2 == 0)
                        row.DefaultCellStyle.BackColor = Color.White;
                    else
                        row.DefaultCellStyle.BackColor = Color.WhiteSmoke;
                }
            }
        }

        // ================= СТРАНЫ =================
        private void button2_Click(object sender, EventArgs e) // Добавить
        {
            if (string.IsNullOrWhiteSpace(txtCountryName.Text)) return;
            try { DbManager.AddReferenceItem("countries", "name", txtCountryName.Text); LoadDataForTab(tpCountry); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button15_Click(object sender, EventArgs e)  // Изменить
        {
            if (dataGridView1.SelectedRows.Count == 0 || string.IsNullOrWhiteSpace(textBox1.Text)) return;
            try
            {
                int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
                DbManager.UpdateReferenceItem("material", "id", id, "name", textBox1.Text);
                LoadDataForTab(tpMaterial);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button1_Click(object sender, EventArgs e) // Удалить
        {
            if (dgvCountry.SelectedRows.Count == 0) return;

            // ДОБАВИТЬ ЭТО: Подтверждение
            DialogResult result = MessageBox.Show("Вы уверены, что хотите удалить выбранную запись?",
                                                  "Подтверждение удаления",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);
            if (result == DialogResult.No) return;
            // КОНЕЦ ПОДТВЕРЖДЕНИЯ

            try
            {
                int id = Convert.ToInt32(dgvCountry.SelectedRows[0].Cells["id"].Value);
                DbManager.DeleteReferenceItem("countries", "id", id);
                LoadDataForTab(tpCountry);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        // ================= МАТЕРИАЛЫ =================
        private void button4_Click(object sender, EventArgs e) // Добавить
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text)) return;
            try { DbManager.AddReferenceItem("material", "name", textBox1.Text); LoadDataForTab(tpMaterial); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button5_Click(object sender, EventArgs e) // Изменить
        {
            if (dataGridView1.SelectedRows.Count == 0 || string.IsNullOrWhiteSpace(textBox1.Text)) return;
            try
            {
                int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
                DbManager.UpdateReferenceItem("material", "id", id, "name", textBox1.Text);
                LoadDataForTab(tpMaterial);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button3_Click(object sender, EventArgs e) // Удалить
        {
            if (dgvCountry.SelectedRows.Count == 0) return;

            // ДОБАВИТЬ ЭТО: Подтверждение
            DialogResult result = MessageBox.Show("Вы уверены, что хотите удалить выбранную запись?",
                                                  "Подтверждение удаления",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);
            if (result == DialogResult.No) return;
            // КОНЕЦ ПОДТВЕРЖДЕНИЯ

            try
            {
                int id = Convert.ToInt32(dgvCountry.SelectedRows[0].Cells["id"].Value);
                DbManager.DeleteReferenceItem("countries", "id", id);
                LoadDataForTab(tpCountry);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        // ================= КАТЕГОРИИ =================
        private void button7_Click(object sender, EventArgs e) // Добавить
        {
            if (string.IsNullOrWhiteSpace(textBox3.Text)) return;
            try { DbManager.AddReferenceItem("categories", "name", textBox3.Text, "descript", textBox4.Text); LoadDataForTab(tpCategory); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button8_Click(object sender, EventArgs e) // Изменить
        {
            if (dataGridView2.SelectedRows.Count == 0 || string.IsNullOrWhiteSpace(textBox3.Text)) return;
            try
            {
                int id = Convert.ToInt32(dataGridView2.SelectedRows[0].Cells["categ_id"].Value);
                DbManager.UpdateReferenceItem("categories", "categ_id", id, "name", textBox3.Text, "descript", textBox2.Text);
                LoadDataForTab(tpCategory);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
        

        private void button6_Click(object sender, EventArgs e) // Удалить
        {
            if (dgvCountry.SelectedRows.Count == 0) return;

            // ДОБАВИТЬ ЭТО: Подтверждение
            DialogResult result = MessageBox.Show("Вы уверены, что хотите удалить выбранную запись?",
                                                  "Подтверждение удаления",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);
            if (result == DialogResult.No) return;
            // КОНЕЦ ПОДТВЕРЖДЕНИЯ

            try
            {
                int id = Convert.ToInt32(dgvCountry.SelectedRows[0].Cells["id"].Value);
                DbManager.DeleteReferenceItem("countries", "id", id);
                LoadDataForTab(tpCountry);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }


        // ================= ЦВЕТА =================
        private void txtCountryName_TextChanged(object sender, EventArgs e)
        {
            LoadDataForTab(tpCountry);
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            LoadDataForTab(tpMaterial);
        }

        private void textBox3_TextChanged(object sender, EventArgs e)
        {
            LoadDataForTab(tpCategory);
        }


        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button12_Click(object sender, EventArgs e) // Удалить
        {
            if (dgvCountry.SelectedRows.Count == 0) return;

            // ДОБАВИТЬ ЭТО: Подтверждение
            DialogResult result = MessageBox.Show("Вы уверены, что хотите удалить выбранную запись?",
                                                  "Подтверждение удаления",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);
            if (result == DialogResult.No) return;
            // КОНЕЦ ПОДТВЕРЖДЕНИЯ

            try
            {
                int id = Convert.ToInt32(dgvCountry.SelectedRows[0].Cells["id"].Value);
                DbManager.DeleteReferenceItem("countries", "id", id);
                LoadDataForTab(tpCountry);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            
        }

        /// <summary>
        /// Кнопка "Добавить" для категорий (дубликат button7_Click).
        /// </summary>
        private void button7_Click_1(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox3.Text)) return;
            try { DbManager.AddReferenceItem("categories", "name", textBox3.Text, "descript", textBox2.Text); LoadDataForTab(tpCategory); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        /// <summary>
        /// Кнопка "Изменить" для категорий (дубликат button8_Click).
        /// </summary>
        private void button8_Click_1(object sender, EventArgs e)
        {
            if (dataGridView2.SelectedRows.Count == 0 || string.IsNullOrWhiteSpace(textBox3.Text)) return;
            try
            {
                int id = Convert.ToInt32(dataGridView2.SelectedRows[0].Cells["categ_id"].Value);
                DbManager.UpdateReferenceItem("categories", "categ_id", id, "name", textBox3.Text, "descript", textBox4.Text);
                LoadDataForTab(tpCategory);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
        

        private void button6_Click_1(object sender, EventArgs e)
        {
            if (dataGridView2.SelectedRows.Count == 0) return;
            try { int id = Convert.ToInt32(dataGridView2.SelectedRows[0].Cells["categ_id"].Value); DbManager.DeleteReferenceItem("categories", "categ_id", id); LoadDataForTab(tpCategory); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button10_Click(object sender, EventArgs e) // Добавить
        {
            if (string.IsNullOrWhiteSpace(textBox4.Text)) return;
            try { DbManager.AddReferenceItem("colors", "name", textBox4.Text); LoadDataForTab(tpColor); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button11_Click(object sender, EventArgs e) // Изменить
        {
            if (dataGridView3.SelectedRows.Count == 0 || string.IsNullOrWhiteSpace(textBox4.Text)) return;
            try
            {
                int id = Convert.ToInt32(dataGridView3.SelectedRows[0].Cells["id"].Value);
                DbManager.UpdateReferenceItem("colors", "id", id, "name", textBox4.Text);
                LoadDataForTab(tpColor);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button9_Click(object sender, EventArgs e) // Удалить
        {
            if (dgvCountry.SelectedRows.Count == 0) return;

            // ДОБАВИТЬ ЭТО: Подтверждение
            DialogResult result = MessageBox.Show("Вы уверены, что хотите удалить выбранную запись?",
                                                  "Подтверждение удаления",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);
            if (result == DialogResult.No) return;
            // КОНЕЦ ПОДТВЕРЖДЕНИЯ

            try
            {
                int id = Convert.ToInt32(dgvCountry.SelectedRows[0].Cells["id"].Value);
                DbManager.DeleteReferenceItem("countries", "id", id);
                LoadDataForTab(tpCountry);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        // ================= ШАБЛОНЫ =================
        private void button13_Click(object sender, EventArgs e) // Добавить
        {
            if (string.IsNullOrWhiteSpace(textBox5.Text)) return;
            try { DbManager.AddReferenceItem("patterns", "name", textBox5.Text); LoadDataForTab(tpPattern); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void button14_Click(object sender, EventArgs e) // Изменить
        {
            if (dataGridView4.SelectedRows.Count == 0 || string.IsNullOrWhiteSpace(textBox5.Text)) return;
            try
            {
                int id = Convert.ToInt32(dataGridView4.SelectedRows[0].Cells["id"].Value);
                DbManager.UpdateReferenceItem("patterns", "id", id, "name", textBox5.Text);
                LoadDataForTab(tpPattern);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
    }
}