using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Kyrsach
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 1. Загружаем настройки
            DbManager.LoadConfig();

            // 2. Проверяем подключение и наличие БД
            bool isConnected = false;
            try
            {
                using (MySqlConnection conn = new MySqlConnection(DbManager.connStr))
                {
                    conn.Open();
                    isConnected = true;
                }
            }
            catch (MySqlException ex)
            {
                // Если ошибка "Unknown database" (БД не существует) - предлагаем создать
                if (ex.Number == 1049)
                {
                    if (MessageBox.Show("База данных не найдена. Создать её?", "Ошибка", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        try
                        {
                            // Подключаемся к серверу без БД и создаем её
                            string serverConnStr = $"server={Properties.Settings.Default.host};uid={Properties.Settings.Default.uid};pwd={Properties.Settings.Default.pwd};";
                            using (MySqlConnection serverConn = new MySqlConnection(serverConnStr))
                            {
                                serverConn.Open();
                                // Создаем БД
                                MySqlCommand cmd = new MySqlCommand("CREATE DATABASE db11;", serverConn);
                                cmd.ExecuteNonQuery();
                                isConnected = true;
                            }
                        }
                        catch { MessageBox.Show("Не удалось создать БД. Настройте подключение вручную."); }
                    }
                }
            }

            // 3. Если не подключились - открываем настройки
            if (!isConnected)
            {
                SettingForm settings = new SettingForm();
                settings.ShowDialog();
                DbManager.LoadConfig(); // Перезагружаем настройки
            }

            // 4. Запускаем авторизацию
            Application.Run(new AuthForm());
        }
    }
}
