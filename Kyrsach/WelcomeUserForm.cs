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
    /// <summary>
    /// Форма "Главное меню Продавца". 
    /// Открывается после успешной авторизации пользователя с ролью "seller".
    /// Содержит кнопки для создания нового заказа и выхода из учетной записи.
    /// </summary>
    public partial class WelcomeUserForm : Form
    {
        public WelcomeUserForm()
        {
            InitializeComponent();
            timerInactivity.Interval = Properties.Settings.Default.timeout * 1000;
            timerInactivity.Start();
        }

        /// <summary>
        /// Кнопка "Выйти из учетной записи".
        /// Показывает подтверждение, и если пользователь согласен,
        /// скрывает текущую форму и открывает форму авторизации.
        /// </summary>
        private void button2_Click(object sender, EventArgs e)
        {
            // Подтверждение выхода из учетной записи
            DialogResult result = MessageBox.Show("Вы уверены, что хотите выйти из учетной записи?",
                                                  "Подтверждение выхода",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                AuthForm auth = new AuthForm();
                this.Hide();           // Скрываем текущую форму
                auth.ShowDialog();     // Показываем авторизацию и ждем
                this.Close();          // Закрываем текущую форму, когда авторизация завершится
            }
        }

        /// <summary>
        /// Кнопка "Создать заказ". Открывает форму Order_create.
        /// </summary>
        private void button4_Click(object sender, EventArgs e)
        {
            Order_create inv = new Order_create();
            inv.Show();
        }

        /// <summary>
        /// Обработка закрытия формы через крестик.
        /// Спрашивает подтверждение, чтобы предотвратить случайное закрытие программы.
        /// </summary>
        private void WelcomeUserForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Если пользователь закрывает программу через крестик
            if (e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult result = MessageBox.Show("Вы уверены, что хотите выйти из программы?",
                                                      "Подтверждение выхода",
                                                      MessageBoxButtons.YesNo,
                                                      MessageBoxIcon.Question);

                // Если нажали "Нет" - отменяем закрытие
                if (result == DialogResult.No)
                {
                    e.Cancel = true;
                }
            }
        }

        private void timerInactivity_Tick(object sender, EventArgs e)
        {
            timerInactivity.Stop(); // Останавливаем таймер

            // Создаем новую форму авторизации
            AuthForm auth = new AuthForm();
            this.Hide();           // Скрываем текущую форму
            auth.ShowDialog();     // Показываем авторизацию и ждем
            this.Close();          // Закрываем текущую форму, когда авторизация завершится.
        }

        private void WelcomeUserForm_MouseMove(object sender, MouseEventArgs e)
        {
            timerInactivity.Stop();
            timerInactivity.Start();
        }

        private void WelcomeUserForm_MouseDown(object sender, MouseEventArgs e)
        {
            timerInactivity.Stop();
            timerInactivity.Start();
        }
    }
}
