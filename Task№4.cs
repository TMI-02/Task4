using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using System.Text;

namespace TextFileEditor
{
    // Класс для хранения состояния текстового файла (Memento)
    class TextFileMemento
    {
        public string Content { get; private set; }
        public DateTime SaveTime { get; private set; }

        public TextFileMemento(string content)
        {
            Content = content;
            SaveTime = DateTime.Now;
        }
    }

    // Класс текстового файла
    class TextFile
    {
        public string FilePath { get; set; }
        public string Content { get; set; }
        public string Name { get; set; }

        private List<TextFileMemento> history;
        private int currentStateIndex;

        public TextFile()
        {
            FilePath = "";
            Content = "";
            Name = "";
            history = new List<TextFileMemento>();
            currentStateIndex = -1;
        }

        public TextFile(string filePath)
        {
            FilePath = filePath;
            Name = Path.GetFileName(filePath);
            Content = "";
            history = new List<TextFileMemento>();
            currentStateIndex = -1;

            if (File.Exists(filePath))
            {
                Content = File.ReadAllText(filePath);
                SaveState();
            }
        }

        // Сохранение состояния (Memento)
        public void SaveState()
        {
            // Удаляем все состояния после текущего
            if (currentStateIndex < history.Count - 1)
            {
                int count = history.Count - currentStateIndex - 1;
                for (int i = 0; i < count; i++)
                {
                    history.RemoveAt(history.Count - 1);
                }
            }

            TextFileMemento memento = new TextFileMemento(Content);
            history.Add(memento);
            currentStateIndex = history.Count - 1;
        }

        // Откат на одно состояние назад
        public bool Undo()
        {
            if (currentStateIndex > 0)
            {
                currentStateIndex--;
                Content = history[currentStateIndex].Content;
                return true;
            }
            return false;
        }

        // Откат на одно состояние вперед
        public bool Redo()
        {
            if (currentStateIndex < history.Count - 1)
            {
                currentStateIndex++;
                Content = history[currentStateIndex].Content;
                return true;
            }
            return false;
        }

        // Сохранение в файл
        public void SaveToFile()
        {
            File.WriteAllText(FilePath, Content);
            SaveState();
        }

        // Бинарная сериализация
        public void BinarySerialize(string fileName)
        {
            using (FileStream fs = new FileStream(fileName, FileMode.Create))
            {
                using (BinaryWriter writer = new BinaryWriter(fs))
                {
                    writer.Write(FilePath);
                    writer.Write(Content);
                    writer.Write(Name);
                }
            }
        }

        // Бинарная десериализация
        public void BinaryDeserialize(string fileName)
        {
            using (FileStream fs = new FileStream(fileName, FileMode.Open))
            {
                using (BinaryReader reader = new BinaryReader(fs))
                {
                    FilePath = reader.ReadString();
                    Content = reader.ReadString();
                    Name = reader.ReadString();
                }
            }
        }

        // XML сериализация
        public void XmlSerialize(string fileName)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(TextFile));
            using (FileStream fs = new FileStream(fileName, FileMode.Create))
            {
                serializer.Serialize(fs, this);
            }
        }

        // XML десериализация
        public void XmlDeserialize(string fileName)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(TextFile));
            using (FileStream fs = new FileStream(fileName, FileMode.Open))
            {
                TextFile deserialized = (TextFile)serializer.Deserialize(fs);
                FilePath = deserialized.FilePath;
                Content = deserialized.Content;
                Name = deserialized.Name;
            }
        }

        public override string ToString()
        {
            return "Имя: " + Name + ", Путь: " + FilePath + ", Размер: " + Content.Length + " символов";
        }
    }

    // Класс для поиска файлов по ключевым словам
    class FileSearcher
    {
        private string directoryPath;
        private List<string> keywords;
        private List<string> foundFiles;

        public FileSearcher()
        {
            directoryPath = "";
            keywords = new List<string>();
            foundFiles = new List<string>();
        }

        public FileSearcher(string directoryPath)
        {
            this.directoryPath = directoryPath;
            keywords = new List<string>();
            foundFiles = new List<string>();
        }

        public void SetDirectory(string path)
        {
            directoryPath = path;
        }

        public void AddKeyword(string keyword)
        {
            keywords.Add(keyword);
        }

        public void RemoveKeyword(string keyword)
        {
            keywords.Remove(keyword);
        }

        public void ClearKeywords()
        {
            keywords.Clear();
        }

        public List<string> Search()
        {
            foundFiles.Clear();

            if (string.IsNullOrEmpty(directoryPath))
            {
                throw new Exception("Директория не указана.");
            }

            if (keywords.Count == 0)
            {
                throw new Exception("Не указаны ключевые слова для поиска.");
            }

            if (Directory.Exists(directoryPath) == false)
            {
                throw new Exception("Директория не существует.");
            }

            // Получаем все текстовые файлы
            string[] files = Directory.GetFiles(directoryPath, "*.txt");

            foreach (string file in files)
            {
                try
                {
                    string content = File.ReadAllText(file);
                    bool found = false;

                    // Проверяем каждое ключевое слово
                    foreach (string keyword in keywords)
                    {
                        if (content.Contains(keyword))
                        {
                            found = true;
                            break;
                        }
                    }

                    if (found == true)
                    {
                        foundFiles.Add(file);
                    }
                }
                catch (Exception)
                {
                    // Пропускаем файлы, которые не удалось прочитать
                }
            }

            return foundFiles;
        }

        public List<string> GetFoundFiles()
        {
            return foundFiles;
        }

        public List<string> GetKeywords()
        {
            return keywords;
        }
    }

    // Главный класс программы
    class Program
    {
        static TextFile currentFile = null;
        static FileSearcher searcher = new FileSearcher();

        static void Main(string[] args)
        {
            Console.WriteLine("========================================");
            Console.WriteLine("    КОНСОЛЬНЫЙ РЕДАКТОР ТЕКСТОВЫХ ФАЙЛОВ");
            Console.WriteLine("========================================");
            Console.WriteLine();

            bool exit = false;

            while (exit == false)
            {
                Console.WriteLine("ГЛАВНОЕ МЕНЮ:");
                Console.WriteLine("1. Открыть файл");
                Console.WriteLine("2. Создать новый файл");
                Console.WriteLine("3. Редактировать текущий файл");
                Console.WriteLine("4. Сохранить текущий файл");
                Console.WriteLine("5. Отменить изменение (Undo)");
                Console.WriteLine("6. Вернуть изменение (Redo)");
                Console.WriteLine("7. Бинарная сериализация");
                Console.WriteLine("8. Бинарная десериализация");
                Console.WriteLine("9. XML сериализация");
                Console.WriteLine("10. XML десериализация");
                Console.WriteLine("11. Поиск файлов по ключевым словам");
                Console.WriteLine("12. Индексация файлов в директории");
                Console.WriteLine("13. Показать информацию о текущем файле");
                Console.WriteLine("14. Выход");
                Console.Write("\nВыберите действие: ");

                string choice = Console.ReadLine();
                Console.WriteLine();

                try
                {
                    if (choice == "1")
                    {
                        OpenFile();
                    }
                    else if (choice == "2")
                    {
                        CreateNewFile();
                    }
                    else if (choice == "3")
                    {
                        EditFile();
                    }
                    else if (choice == "4")
                    {
                        SaveFile();
                    }
                    else if (choice == "5")
                    {
                        UndoChange();
                    }
                    else if (choice == "6")
                    {
                        RedoChange();
                    }
                    else if (choice == "7")
                    {
                        BinarySerialize();
                    }
                    else if (choice == "8")
                    {
                        BinaryDeserialize();
                    }
                    else if (choice == "9")
                    {
                        XmlSerialize();
                    }
                    else if (choice == "10")
                    {
                        XmlDeserialize();
                    }
                    else if (choice == "11")
                    {
                        SearchFiles();
                    }
                    else if (choice == "12")
                    {
                        IndexFiles();
                    }
                    else if (choice == "13")
                    {
                        ShowFileInfo();
                    }
                    else if (choice == "14")
                    {
                        exit = true;
                        Console.WriteLine("До свидания!");
                    }
                    else
                    {
                        Console.WriteLine("Неверный выбор. Попробуйте снова.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ошибка: " + ex.Message);
                }

                Console.WriteLine();
                Console.WriteLine("Нажмите любую клавишу для продолжения...");
                Console.ReadKey();
                Console.Clear();
            }
        }

        static void OpenFile()
        {
            Console.Write("Введите путь к файлу: ");
            string path = Console.ReadLine();

            if (File.Exists(path) == false)
            {
                Console.WriteLine("Файл не существует.");
                return;
            }

            currentFile = new TextFile(path);
            Console.WriteLine("Файл успешно открыт!");
            Console.WriteLine();
            Console.WriteLine("Содержимое файла:");
            Console.WriteLine("----------------------------------------");
            Console.WriteLine(currentFile.Content);
            Console.WriteLine("----------------------------------------");
        }

        static void CreateNewFile()
        {
            Console.Write("Введите путь для нового файла: ");
            string path = Console.ReadLine();

            if (File.Exists(path) == true)
            {
                Console.WriteLine("Файл уже существует.");
                return;
            }

            currentFile = new TextFile(path);
            currentFile.Content = "";
            Console.WriteLine("Новый файл создан!");
        }

        static void EditFile()
        {
            if (currentFile == null)
            {
                Console.WriteLine("Сначала откройте или создайте файл.");
                return;
            }

            Console.WriteLine("Текущее содержимое файла:");
            Console.WriteLine("----------------------------------------");
            Console.WriteLine(currentFile.Content);
            Console.WriteLine("----------------------------------------");
            Console.WriteLine();

            Console.WriteLine("Введите новый текст (для завершения введите пустую строку):");
            Console.WriteLine("----------------------------------------");

            StringBuilder newContent = new StringBuilder();
            string line = "";

            while (true)
            {
                line = Console.ReadLine();
                if (line == "")
                {
                    break;
                }
                newContent.AppendLine(line);
            }

            // Сохраняем состояние перед изменением
            currentFile.SaveState();
            currentFile.Content = newContent.ToString();
            Console.WriteLine("Файл успешно отредактирован!");
        }

        static void SaveFile()
        {
            if (currentFile == null)
            {
                Console.WriteLine("Нет открытого файла.");
                return;
            }

            currentFile.SaveToFile();
            Console.WriteLine("Файл сохранен!");
        }

        static void UndoChange()
        {
            if (currentFile == null)
            {
                Console.WriteLine("Нет открытого файла.");
                return;
            }

            if (currentFile.Undo() == true)
            {
                Console.WriteLine("Изменение отменено!");
                Console.WriteLine();
                Console.WriteLine("Текущее содержимое:");
                Console.WriteLine("----------------------------------------");
                Console.WriteLine(currentFile.Content);
                Console.WriteLine("----------------------------------------");
            }
            else
            {
                Console.WriteLine("Нет действий для отмены.");
            }
        }

        static void RedoChange()
        {
            if (currentFile == null)
            {
                Console.WriteLine("Нет открытого файла.");
                return;
            }

            if (currentFile.Redo() == true)
            {
                Console.WriteLine("Изменение возвращено!");
                Console.WriteLine();
                Console.WriteLine("Текущее содержимое:");
                Console.WriteLine("----------------------------------------");
                Console.WriteLine(currentFile.Content);
                Console.WriteLine("----------------------------------------");
            }
            else
            {
                Console.WriteLine("Нет действий для возврата.");
            }
        }

        static void BinarySerialize()
        {
            if (currentFile == null)
            {
                Console.WriteLine("Нет открытого файла.");
                return;
            }

            Console.Write("Введите имя файла для бинарной сериализации: ");
            string fileName = Console.ReadLine();

            currentFile.BinarySerialize(fileName);
            Console.WriteLine("Бинарная сериализация выполнена!");
        }

        static void BinaryDeserialize()
        {
            Console.Write("Введите имя файла для бинарной десериализации: ");
            string fileName = Console.ReadLine();

            if (File.Exists(fileName) == false)
            {
                Console.WriteLine("Файл не существует.");
                return;
            }

            currentFile = new TextFile();
            currentFile.BinaryDeserialize(fileName);
            Console.WriteLine("Бинарная десериализация выполнена!");
            Console.WriteLine();
            Console.WriteLine("Содержимое файла:");
            Console.WriteLine("----------------------------------------");
            Console.WriteLine(currentFile.Content);
            Console.WriteLine("----------------------------------------");
        }

        static void XmlSerialize()
        {
            if (currentFile == null)
            {
                Console.WriteLine("Нет открытого файла.");
                return;
            }

            Console.Write("Введите имя файла для XML сериализации: ");
            string fileName = Console.ReadLine();

            currentFile.XmlSerialize(fileName);
            Console.WriteLine("XML сериализация выполнена!");
        }

        static void XmlDeserialize()
        {
            Console.Write("Введите имя файла для XML десериализации: ");
            string fileName = Console.ReadLine();

            if (File.Exists(fileName) == false)
            {
                Console.WriteLine("Файл не существует.");
                return;
            }

            currentFile = new TextFile();
            currentFile.XmlDeserialize(fileName);
            Console.WriteLine("XML десериализация выполнена!");
            Console.WriteLine();
            Console.WriteLine("Содержимое файла:");
            Console.WriteLine("----------------------------------------");
            Console.WriteLine(currentFile.Content);
            Console.WriteLine("----------------------------------------");
        }

        static void SearchFiles()
        {
            Console.Write("Введите путь к директории для поиска: ");
            string directory = Console.ReadLine();

            if (Directory.Exists(directory) == false)
            {
                Console.WriteLine("Директория не существует.");
                return;
            }

            searcher.SetDirectory(directory);
            searcher.ClearKeywords();

            Console.WriteLine("Введите ключевые слова для поиска (по одному, для завершения введите пустую строку):");

            while (true)
            {
                Console.Write("Ключевое слово: ");
                string keyword = Console.ReadLine();

                if (keyword == "")
                {
                    break;
                }

                searcher.AddKeyword(keyword);
            }

            if (searcher.GetKeywords().Count == 0)
            {
                Console.WriteLine("Не введено ни одного ключевого слова.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("Выполняется поиск...");
            List<string> foundFiles = searcher.Search();

            Console.WriteLine();
            Console.WriteLine("Найденные файлы:");
            Console.WriteLine("----------------------------------------");

            if (foundFiles.Count == 0)
            {
                Console.WriteLine("Файлы не найдены.");
            }
            else
            {
                for (int i = 0; i < foundFiles.Count; i++)
                {
                    Console.WriteLine((i + 1) + ". " + foundFiles[i]);
                }
                Console.WriteLine();
                Console.WriteLine("Всего найдено: " + foundFiles.Count + " файлов.");
            }
            Console.WriteLine("----------------------------------------");
        }

        static void IndexFiles()
        {
            Console.Write("Введите путь к директории для индексации: ");
            string directory = Console.ReadLine();

            if (Directory.Exists(directory) == false)
            {
                Console.WriteLine("Директория не существует.");
                return;
            }

            Console.Write("Введите ключевое слово для индексации: ");
            string keyword = Console.ReadLine();

            if (string.IsNullOrEmpty(keyword))
            {
                Console.WriteLine("Ключевое слово не может быть пустым.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("Выполняется индексация...");

            searcher.SetDirectory(directory);
            searcher.ClearKeywords();
            searcher.AddKeyword(keyword);

            List<string> indexedFiles = searcher.Search();

            Console.WriteLine();
            Console.WriteLine("Результаты индексации:");
            Console.WriteLine("----------------------------------------");

            if (indexedFiles.Count == 0)
            {
                Console.WriteLine("Файлы, содержащие ключевое слово '" + keyword + "', не найдены.");
            }
            else
            {
                Console.WriteLine("Найдено " + indexedFiles.Count + " файлов, содержащих ключевое слово '" + keyword + "':");
                Console.WriteLine();

                foreach (string file in indexedFiles)
                {
                    string fileName = Path.GetFileName(file);
                    string content = File.ReadAllText(file);
                    int count = CountOccurrences(content, keyword);

                    Console.WriteLine("- " + fileName);
                    Console.WriteLine("  Путь: " + file);
                    Console.WriteLine("  Количество вхождений: " + count);
                    Console.WriteLine();
                }
            }
            Console.WriteLine("----------------------------------------");
        }

        static int CountOccurrences(string text, string keyword)
        {
            int count = 0;
            int index = 0;

            while (true)
            {
                index = text.IndexOf(keyword, index);
                if (index == -1)
                {
                    break;
                }
                count++;
                index = index + keyword.Length;
            }

            return count;
        }

        static void ShowFileInfo()
        {
            if (currentFile == null)
            {
                Console.WriteLine("Нет открытого файла.");
                return;
            }

            Console.WriteLine("Информация о текущем файле:");
            Console.WriteLine("----------------------------------------");
            Console.WriteLine(currentFile.ToString());
            Console.WriteLine("----------------------------------------");
            Console.WriteLine();
            Console.WriteLine("Содержимое:");
            Console.WriteLine("----------------------------------------");
            Console.WriteLine(currentFile.Content);
            Console.WriteLine("----------------------------------------");
        }
    }
}