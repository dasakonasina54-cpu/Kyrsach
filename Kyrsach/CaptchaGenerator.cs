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
            char[] code = new char[4];
            for (int i = 0; i < code.Length; i++)
            {
                code[i] = Chars[Rnd.Next(Chars.Length)];
            }
            Text = new string(code);

            Bitmap bmp = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);

                // Выбираем случайный стиль помех (всего 5 вариантов)
                int style = Rnd.Next(1, 6);

                if (style == 1)
                {
                    // Стиль 1: Линии
                    for (int i = 0; i < 20; i++)
                        g.DrawLine(new Pen(Color.LightGray, 1), Rnd.Next(width), Rnd.Next(height), Rnd.Next(width), Rnd.Next(height));
                }
                else if (style == 2)
                {
                    // Стиль 2: Точки
                    for (int i = 0; i < 200; i++)
                        bmp.SetPixel(Rnd.Next(width), Rnd.Next(height), Color.Gray);
                }
                else if (style == 3)
                {
                    // Стиль 3: Эллипсы
                    for (int i = 0; i < 10; i++)
                        g.DrawEllipse(new Pen(Color.LightBlue, 1), Rnd.Next(width), Rnd.Next(height), Rnd.Next(20), Rnd.Next(20));
                }
                else if (style == 4)
                {
                    // Стиль 4: Зигзаги (линии с разными углами)
                    for (int i = 0; i < 10; i++)
                    {
                        int x1 = Rnd.Next(width), y1 = Rnd.Next(height);
                        g.DrawLine(new Pen(Color.LightGreen, 1), x1, y1, x1 + Rnd.Next(-30, 30), y1 + Rnd.Next(-30, 30));
                    }
                }
                else
                {
                    // Стиль 5: Текст-шум (мелкие символы на фоне)
                    for (int i = 0; i < 30; i++)
                        g.DrawString(Chars[Rnd.Next(Chars.Length)].ToString(), new Font("Arial", 8), Brushes.LightGray, Rnd.Next(width), Rnd.Next(height));
                }

                // Рисуем сами символы кода
                for (int i = 0; i < code.Length; i++)
                {
                    Font font = new Font("Arial", Rnd.Next(16, 22), FontStyle.Bold | FontStyle.Italic);
                    float x = 10 + (i * 30) + Rnd.Next(-5, 5);
                    float y = Rnd.Next(5, 15);
                    g.TranslateTransform(x, y);
                    g.RotateTransform(Rnd.Next(-15, 15));
                    g.DrawString(code[i].ToString(), font, Brushes.Black, 0, 0);
                    g.ResetTransform();
                }
            }
            return bmp;
        }
    }
}
