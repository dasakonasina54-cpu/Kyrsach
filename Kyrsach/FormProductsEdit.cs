using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Kyrsach
{
    /// <summary>
    /// Форма "Изменение товара". Предназначена для редактирования данных уже существующего товара.
    /// Открывается из формы "Учет товаров" при нажатии на кнопку "Изменить".
    /// </summary>
    public partial class FormProductsEdit : Form
    {
        private int _productId;
        private string _selectedImagePath = "";

        /// <summary>
        /// Конструктор формы. Принимает ID товара, который нужно отредактировать.
        /// </summary>
        public FormProductsEdit(int productId)
        {
            InitializeComponent();
            _productId = productId;
        }

        /// <summary>
        /// Загрузка формы. Заполнение списков и загрузка данных товара.
        /// </summary>
        private void FormProductsEdit_Load(object sender, EventArgs e)
        {
            LoadComboBoxes();   // Заполняем списки
            LoadProductData();  // Загружаем данные товара

            // Принудительно вызываем событие, чтобы поля скрылись/показались
            cmbProductType_SelectedIndexChanged(null, null);
        }

        /// <summary>
        /// Заполнение всех ComboBox (выпадающих списков) данными из справочников БД.
        /// </summary>
        private void LoadComboBoxes()
        {
            try
            {
                // Заполняем Тип товара
                cmbProductType.Items.Clear();
                cmbProductType.Items.AddRange(new object[] { "Очки", "Линзы", "Аксессуары" });
                cmbProductType.SelectedIndex = 0;

                // Заполняем из БД
                cmbCategory.DataSource = DbManager.GetReferenceData("categories", "name");
                cmbCategory.DisplayMember = "name"; cmbCategory.ValueMember = "categ_id";

                cmbCountry.DataSource = DbManager.GetReferenceData("countries", "name");
                cmbCountry.DisplayMember = "name"; cmbCountry.ValueMember = "id";

                cmbMaterial.DataSource = DbManager.GetReferenceData("material", "name");
                cmbMaterial.DisplayMember = "name"; cmbMaterial.ValueMember = "id";

                cmbPattern.DataSource = DbManager.GetReferenceData("patterns", "name");
                cmbPattern.DisplayMember = "name"; cmbPattern.ValueMember = "id";

                cmbColor.DataSource = DbManager.GetReferenceData("colors", "name");
                cmbColor.DisplayMember = "name"; cmbColor.ValueMember = "id";

                // Заполняем Диоптрии и Цвет линз (вручную)
                cmbWidth.DataSource = DbManager.GetReferenceData("diopters", "name");
                cmbWidth.DisplayMember = "name";

                cmbLength.DataSource = DbManager.GetReferenceData("lens_colors", "name");
                cmbLength.DisplayMember = "name";
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки списков: " + ex.Message); }
        }

        /// <summary>
        /// Загрузка данных выбранного товара из БД в поля формы.
        /// </summary>
        private void LoadProductData()
        {
            DataTable dt = DbManager.GetProductById(_productId);
            if (dt.Rows.Count > 0)
            {
                DataRow row = dt.Rows[0];
                txtName.Text = row["name"].ToString();
                txtDescription.Text = row["description"].ToString();
                txtArticle.Text = row["article"].ToString();
                txtManufacturer.Text = row["manufacturer"].ToString();
                cmbCountry.Text = row["country"].ToString();
                cmbWidth.Text = row["width"].ToString();
                cmbLength.Text = row["length"].ToString();
                cmbMaterial.Text = row["material"].ToString();
                cmbPattern.Text = row["pattern"].ToString();
                cmbColor.Text = row["color"].ToString();
                txtPrice.Text = row["price"].ToString();
                txtStockQuantity.Text = row["stock_quantity"].ToString();
                cmbCategory.SelectedValue = row["category_id"];

                string type = row["product_type"] != DBNull.Value ? row["product_type"].ToString() : "Очки";
                cmbProductType.Text = type;
            }
        }

        /// <summary>
        /// Событие смены типа товара. Скрывает или показывает поля в зависимости от выбранного типа.
        /// </summary>
        private void cmbProductType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbProductType.SelectedItem == null) return;
            string type = cmbProductType.SelectedItem.ToString();

            // Сначала показываем всё (на случай, если переключаемся обратно на Очки)
            cmbWidth.Visible = true;       // Диоптрии
            cmbLength.Visible = true;      // Цвет линз
            cmbMaterial.Visible = true;    // Материал
            cmbPattern.Visible = true;     // Тип линз
            cmbColor.Visible = true;       // Цвет (оправы)

            if (type == "Очки")
            {
                // Оставляем всё видимым
            }
            else if (type == "Линзы")
            {
                // Для линз скрываем материал оправы и цвет оправы
                cmbMaterial.Visible = false;
                cmbColor.Visible = false;
            }
            else if (type == "Аксессуары")
            {
                // Для аксессуаров скрываем почти всё
                cmbWidth.Visible = false;
                cmbLength.Visible = false;
                cmbMaterial.Visible = false;
                cmbPattern.Visible = false;
                cmbColor.Visible = false;
            }
        }

        /// <summary>
        /// Кнопка "Сохранить". Собирает данные из полей и обновляет товар в БД.
        /// </summary>
        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                decimal price; if (!decimal.TryParse(txtPrice.Text, out price)) { MessageBox.Show("Цена должна быть числом!"); return; }
                int stock; if (!int.TryParse(txtStockQuantity.Text, out stock)) { MessageBox.Show("Количество должно быть числом!"); return; }
                int catId = Convert.ToInt32(cmbCategory.SelectedValue);

                decimal width = 0; if (cmbWidth.Visible && !string.IsNullOrWhiteSpace(cmbWidth.Text)) decimal.TryParse(cmbWidth.Text, out width);
                decimal length = 0; if (cmbLength.Visible && !string.IsNullOrWhiteSpace(cmbLength.Text)) decimal.TryParse(cmbLength.Text, out length);

                string mat = cmbMaterial.Visible ? cmbMaterial.Text : "";
                string pat = cmbPattern.Visible ? cmbPattern.Text : "";
                string type = cmbProductType.Text;
                string savedImagePath = DbManager.SaveImage(_selectedImagePath);

                DbManager.UpdateProduct(_productId, txtName.Text, txtDescription.Text, txtArticle.Text, txtManufacturer.Text,
                    cmbCountry.Text, width, length, mat, pat, cmbColor.Text,
                    price, stock, catId, savedImagePath, type);

                MessageBox.Show("Товар обновлен!");
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        /// <summary>
        /// Кнопка "Загрузить фото". Открывает диалог выбора файла и показывает картинку в PictureBox.
        /// </summary>
        private void btnSelectImage_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                _selectedImagePath = ofd.FileName;
                if (pictureBox1 != null) pictureBox1.Image = Image.FromFile(_selectedImagePath);
            }
        }

        /// <summary>
        /// Кнопка "Отмена". Закрывает форму без сохранения.
        /// </summary>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        /// <summary>
        /// Автоматическая заглавная буква в названии товара.
        /// </summary>
        private void txtName_TextChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtName.Text)) return;
            int pos = txtName.SelectionStart;
            txtName.Text = char.ToUpper(txtName.Text[0]) + txtName.Text.Substring(1);
            txtName.SelectionStart = pos;
        }

        /// <summary>
        /// Валидация поля "Цена": разрешает только цифры, запятую и Backspace.
        /// </summary>
        private void txtPrice_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем цифры, запятую (для копеек) и Backspace
            if (!char.IsDigit(e.KeyChar) && e.KeyChar != ',' && !char.IsControl(e.KeyChar))
                e.Handled = true;
        }

        /// <summary>
        /// Валидация поля "Количество": разрешает только цифры и Backspace.
        /// </summary>
        private void txtStockQuantity_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true;
        }
    }
}