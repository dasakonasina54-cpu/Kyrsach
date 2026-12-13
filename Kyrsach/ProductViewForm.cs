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

namespace Kyrsach
{
    /// <summary>
    /// Форма для визуального отображения товаров в виде карточек.
    /// Реализует макет с тремя колонками: фото, информация, скидка.
    /// </summary>
    public partial class ProductViewForm : Form
    {
        public ProductViewForm()
        {
            InitializeComponent();
        }

        private void ProductViewForm_Load(object sender, EventArgs e)
        {
            try
            {
                // 1. Получаем все товары из базы данных
                DataTable products = DbManager.GetProducts(1, 1000);

                // 2. Для каждого товара создаем карточку
                foreach (DataRow row in products.Rows)
                {
                    Panel card = new Panel();
                    card.Width = 500; // Ширина карточки
                    card.Height = 140; // Высота карточки
                    card.BorderStyle = BorderStyle.FixedSingle;
                    card.BackColor = Color.WhiteSmoke; // Легкий фон для карточки
                    card.Margin = new Padding(10); // Отступы между карточками

                    // --- 1. КАРТИНКА (Левая колонка) ---
                    PictureBox pb = new PictureBox();
                    pb.Size = new Size(120, 120);
                    pb.Location = new Point(10, 10);
                    pb.SizeMode = PictureBoxSizeMode.Zoom;
                    pb.BorderStyle = BorderStyle.FixedSingle;

                    string imgPath = row["image_path"].ToString();
                    string fullPath = Path.Combine(Application.StartupPath, imgPath);

                    if (!string.IsNullOrEmpty(imgPath) && File.Exists(fullPath))
                    {
                        pb.Image = Image.FromFile(fullPath);
                    }
                    else
                    {
                        // Если картинки нет - ставим заглушку из ресурсов
                        pb.Image = Properties.Resources.placeholder;
                    }

                    // --- 2. ИНФОРМАЦИЯ (Центральная колонка) ---
                    Label lblName = new Label
                    {
                        Text = row["name"].ToString(),
                        Location = new Point(140, 10),
                        AutoSize = true,
                        Font = new Font("Arial", 10, FontStyle.Bold)
                    };

                    Label lblDesc = new Label
                    {
                        Text = "Описание: " + row["description"].ToString(),
                        Location = new Point(140, 30),
                        AutoSize = true,
                        MaximumSize = new Size(250, 0) // Чтобы текст переносился на новую строку
                    };

                    Label lblManufacturer = new Label
                    {
                        Text = "Производитель: " + row["manufacturer"].ToString(),
                        Location = new Point(140, 60),
                        AutoSize = true
                    };

                    Label lblPrice = new Label
                    {
                        Text = $"Цена: {row["price"]} руб.",
                        Location = new Point(140, 90),
                        AutoSize = true,
                        Font = new Font("Arial", 9, FontStyle.Regular)
                    };

                    // --- 3. СКИДКА (Правая колонка) ---
                    int stock = Convert.ToInt32(row["stock_quantity"]);
                    int discount = 0;

                    if (stock > 1000) discount = 20;
                    else if (stock > 500) discount = 15;
                    else if (stock > 200) discount = 10;

                    Label lblDiscount = new Label
                    {
                        Text = discount > 0 ? $"Скидка:\n{discount}%" : "Без скидки",
                        Location = new Point(400, 40),
                        AutoSize = true,
                        Font = new Font("Arial", 12, FontStyle.Bold),
                        ForeColor = discount > 0 ? Color.Red : Color.Gray,
                        TextAlign = ContentAlignment.MiddleCenter
                    };

                    // Добавляем все элементы на карточку
                    card.Controls.Add(pb);
                    card.Controls.Add(lblName);
                    card.Controls.Add(lblDesc);
                    card.Controls.Add(lblManufacturer);
                    card.Controls.Add(lblPrice);
                    card.Controls.Add(lblDiscount);

                    // Добавляем карточку на панель
                    flowLayoutPanel1.Controls.Add(card);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message);
            }
        }
    }
}
