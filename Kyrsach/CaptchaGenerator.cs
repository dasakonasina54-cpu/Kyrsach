using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kyrsach
{
    /// <summary>
    /// Класс для генерации капчи (картинки с кодом).
    /// Используется на форме авторизации для защиты от автоматического подбора паролей.
    /// </summary>
    public class CaptchaGenerator
    {
        // Набор символов, из которых состоит капча.
        // Исключены похожие символы (I, 1, O, 0), чтобы пользователь не путался.
        private static readonly char[] Chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();

        private static readonly Random Rnd = new Random();

        public string Text { get; private set; }

        /// <summary>
        /// Генерирует новую капчу и возвращает её изображение.
        /// </summary>
        /// <param name="width">Ширина картинки</param>
        /// <param name="height">Высота картинки</param>
        /// <returns>Объект Bitmap с нарисованной капчей</returns>
        public Bitmap Generate(int width = 150, int height = 50)
        {
            // 1. Генерируем случайный код из 4 символов
            char[] code = new char[4];
            for (int i = 0; i < code.Length; i++)
            {
                code[i] = Chars[Rnd.Next(Chars.Length)];
            }
            Text = new string(code);
            // 2. Создаем пустое изображение
            Bitmap bmp = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                // 3. Рисуем линии-помехи (чтобы затруднить распознавание капчи роботами)
                for (int i = 0; i < 15; i++)
                {
                    g.DrawLine(new Pen(Color.LightGray, 1),
                        Rnd.Next(width), Rnd.Next(height),
                        Rnd.Next(width), Rnd.Next(height));
                }
                // 4. Рисуем точки-помехи (шум)
                for (int i = 0; i < 100; i++)
                {
                    bmp.SetPixel(Rnd.Next(width), Rnd.Next(height), Color.Gray);
                }
                // 5. Рисуем символы кода
                for (int i = 0; i < code.Length; i++)
                {
                    Font font = new Font("Arial", Rnd.Next(16, 22), FontStyle.Bold | FontStyle.Italic);

                    float x = 10 + (i * 30) + Rnd.Next(-5, 5);
                    float y = Rnd.Next(5, 15);
                    // Поворачиваем символ на случайный угол (от -15 до 15 градусов)
                    g.TranslateTransform(x, y);
                    g.RotateTransform(Rnd.Next(-15, 15));
                    g.DrawString(code[i].ToString(), font, Brushes.Black, 0, 0);
                    // Сбрасываем трансформацию для следующего символа
                    g.ResetTransform();
                }
            }

            return bmp; // Возвращаем готовую картинку
        }
    }
}
