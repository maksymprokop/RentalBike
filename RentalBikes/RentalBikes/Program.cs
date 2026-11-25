using System;
using System.Globalization;
using System.Text;

namespace RentalBikes
{
    internal class Program
    {
        // Місткість сховища
        const int Capacity = 100;

        // Кількість моделей велосипедів
        const int ModelCount = 5;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            
            int[] ids = new int[Capacity];
            int[] modelCodes = new int[Capacity];
            string[] clients = new string[Capacity];
            DateTime[] issuedAt = new DateTime[Capacity];
            int[] hours = new int[Capacity];
            double[] tariffs = new double[Capacity];
            double[] deposits = new double[Capacity];
            bool[] returned = new bool[Capacity];
            
            int count = 0;
            int nextId = 1;
            bool running = true;

            while (running)
            {
                ShowMenu();
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        ShowNotReady();
                        Pause();
                        break;
                    case "2":
                        AddIssue(ids, modelCodes, clients, issuedAt,
                            hours, tariffs, deposits, returned,
                            ref count, ref nextId);
                        Pause();
                        break;
                    case "3": case "4": case "5": case "6": case "7": case "8": case "9":
                        ShowNotReady();
                        Pause();
                        break;
                    case "10":
                        ShowNotReady();
                        Pause();
                        break;
                    case "0": running = false; break;
                    default: ShowUnknownChoice(); Pause(); break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню й запрошення до вибору
        static void ShowMenu()
        {
            Console.WriteLine("=== Прокат велосипедів ===");
            Console.WriteLine("1 — показати всі записи");
            Console.WriteLine("2 — додати запис");
            Console.WriteLine("3 — знайти за умовою");
            Console.WriteLine("4 — змінити запис");
            Console.WriteLine("5 — видалити запис");
            Console.WriteLine("6 — зведена таблиця");
            Console.WriteLine("7 — зберегти у файл");
            Console.WriteLine("8 — завантажити з файлу");
            Console.WriteLine("9 — експорт у CSV");
            Console.WriteLine("10 — заповнити тестовими записами");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Чекає натискання клавіші й очищає екран
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        // Повідомляє, що такого пункту меню немає
        static void ShowUnknownChoice()
        {
            Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
        }

        // Повідомляє, що пункт меню ще не реалізовано
        static void ShowNotReady()
        {
            Console.WriteLine("Поки не зроблено.");
        }

        // Питає ціле число в межах [min; max] і повторює запит, доки не отримає прийнятне
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();
                int value;

                if (!int.TryParse(text, out value))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                }
                else if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Питає дійсне число в межах і повторює запит, доки не отримає прийнятне
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine() ?? "";
                text = text.Trim().Replace(',', '.');
                double value;

                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    || double.IsNaN(value))
                {
                    Console.WriteLine("Помилка: введіть число, наприклад 2,5.");
                }
                else if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Питає рядок довжиною від minLength до maxLength символів
        static string ReadText(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length >= minLength && text.Length <= maxLength)
                {
                    return text;
                }

                Console.WriteLine($"Помилка: потрібно від {minLength} до {maxLength} символів.");
            }
        }

        // Питає «так» або «ні» й повертає true для «так»
        static bool ReadBool(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text == "так")
                {
                    return true;
                }
                if (text == "ні")
                {
                    return false;
                }

                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }

        // Питає дату й час у форматі дд.мм.рррр гг:хх; майбутнє й надто давні дати відхиляє
        static DateTime ReadDateTime(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();
                DateTime value;

                if (!DateTime.TryParseExact(text, "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
                {
                    Console.WriteLine("Помилка: введіть дату й час у форматі дд.мм.рррр гг:хх, наприклад 15.11.2026 14:30.");
                }
                else if (value > DateTime.Now)
                {
                    Console.WriteLine("Помилка: дата видачі не може бути в майбутньому.");
                }
                else if (value.Year < 2000)
                {
                    Console.WriteLine("Помилка: дата надто давня.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Додає запис: спершу збирає всі поля в локальні змінні й лише потім пише в масиви.
        static void AddIssue(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            ref int count, ref int nextId)
        {
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            string client = ReadText("Клієнт (2–20 символів): ", 2, 20);
            int modelCode = ReadInt($"Код моделі велосипеда (1–{ModelCount}): ", 1, ModelCount);
            DateTime issued = ReadDateTime("Дата й час видачі (дд.мм.рррр гг:хх): ");
            int rentHours = ReadInt("Кількість годин (1–72): ", 1, 72);
            double tariff = ReadDouble("Тариф за годину, грн (1–1000): ", 1, 1000);
            double deposit = ReadDouble("Застава, грн (0–10000): ", 0, 10000);
            bool isReturned = ReadBool("Чи повернено (так/ні): ");

            ids[count] = nextId;
            modelCodes[count] = modelCode;
            clients[count] = client;
            issuedAt[count] = issued;
            hours[count] = rentHours;
            tariffs[count] = tariff;
            deposits[count] = deposit;
            returned[count] = isReturned;

            count++;
            nextId++;

            Console.WriteLine($"Додано запис №{ids[count - 1]}.");
        }
    }
}