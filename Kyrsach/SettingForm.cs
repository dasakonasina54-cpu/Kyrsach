using MySql.Data.MySqlClient;
using NetOffice.VBIDEApi;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Kyrsach
{
    /// <summary>
    /// Форма "Настройки БД" (Настройки подключения).
    /// Предназначена для изменения параметров подключения к базе данных MySQL
    /// без перекомпиляции программы. Вызывается по кнопке-шестеренке на форме авторизации.
    /// </summary>
    public partial class SettingForm : Form
    {
        public SettingForm()
        {
            InitializeComponent();

        }

        /// <summary>
        /// Загрузка текущих настроек при открытии формы.
        /// Читает значения из файла конфигурации (App.config) и подставляет их в поля.
        /// </summary>
        private void SettingsForm_Load(object sender, EventArgs e)
        {
            Configuration currentConfig = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            txtServer.Text = currentConfig.AppSettings.Settings["host"].Value;
            txtDatabase.Text = currentConfig.AppSettings.Settings["database"].Value;
            txtUser.Text = currentConfig.AppSettings.Settings["uid"].Value;
            txtPassword.Text = currentConfig.AppSettings.Settings["pwd"].Value;

            txtTimeout.Text = Properties.Settings.Default.timeout.ToString();
        }

        /// <summary>
        /// Кнопка "Установить соединение". Проверяет, можно ли подключиться к БД с введенными параметрами.
        /// </summary> 
        private void btnTest_Click(object sender, EventArgs e)
        {
            try
            {
                string h = txtServer.Text;
                string d = txtDatabase.Text;
                string u = txtUser.Text;
                string p = txtPassword.Text;

                string connectionStr = $"server={h};uid={u};pwd={p};database={d};";

                using (MySqlConnection con = new MySqlConnection(connectionStr))
                {
                    con.Open();
                    MessageBox.Show("Успешное подключение к СУБД!", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("Unable to connect") || ex.Message.Contains("Access denied"))
                {
                    MessageBox.Show("Не удалось подключиться к базе данных.\n\nПроверьте правильность введенного IP-адреса (Сервера), логина и пароля. Убедитесь, что сервер MySQL запущен.",
                                    "Ошибка подключения",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);
                }
                else
                {
                    // Для остальных технических ошибок.
                    MessageBox.Show("Ошибка подключения: " + ex.Message,
                                    "Ошибка",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Кнопка "Сохранить". Записывает введенные параметры в настройки проекта (Properties.Settings)
        /// и сохраняет их на диск (в файл конфигурации рядом с .exe).
        /// </summary>
        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                // Записываем в свойства проекта
                Properties.Settings.Default.host = txtServer.Text;
                Properties.Settings.Default.database = txtDatabase.Text;
                Properties.Settings.Default.uid = txtUser.Text;
                Properties.Settings.Default.pwd = txtPassword.Text;

                // Сохраняем таймаут
                Properties.Settings.Default.timeout = Convert.ToInt32(txtTimeout.Text);

                // Сохраняем все настройки на диск
                Properties.Settings.Default.Save();

                MessageBox.Show("Настройки сохранены! Перезапустите программу.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }
    }
}
