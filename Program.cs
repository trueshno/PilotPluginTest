using System;
using System.Collections.Generic;
using System.Globalization;

namespace PilotPluginTest
{
    // Модели данных из "системы" (менять нельзя)
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
    }
    public class WorkTask
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public DateTime? Deadline { get; set; } // Может быть не указан!
        public bool IsCompleted { get; set; }
        public User Assignee { get; set; } // Может быть не назначен!
    }
    // Имитация сервиса отправки сообщений
    public interface INotificationService
    {
        void SendEmail(string email, string subject, string body);
    }
    // TODO: Необходимо реализовать этот класс
    public class DeadlineNotifierPlugin
    {
        private readonly INotificationService _notifier;
        public DeadlineNotifierPlugin(INotificationService notifier)
        {
            _notifier = notifier;
        }

        // Метод запускается системой раз в день
        public void ProcessTasks(List<WorkTask> tasks, DateTime currentDate)
        {
            if (tasks == null) return;

            var today = currentDate.Date;
            var seenIds = new HashSet<int>();

            foreach (var task in tasks)
            {
                if (task == null) continue;

                if (task.IsCompleted) continue;
                if (task.Deadline == null) continue;
                if (task.Assignee == null) continue;
                if (!task.Assignee.IsActive) continue;
                if (string.IsNullOrWhiteSpace(task.Assignee.Email)) continue;

                if (!seenIds.Add(task.Id)) continue;

                var deadlineDate = task.Deadline.Value.Date;
                var email = task.Assignee.Email;
                var name = task.Assignee.FullName;
                var title = task.Title;

                if (deadlineDate == today.AddDays(1))
                {
                    _notifier.SendEmail(
                        email,
                        "Напоминание: завтра дедлайн",
                        $"Задача '{title}' должна быть выполнена до {deadlineDate:dd.MM.yyyy}");
                }
                else if (deadlineDate < today)
                {
                    var daysOverdue = (today - deadlineDate).Days;
                    _notifier.SendEmail(
                        email,
                        "ПРОСРОЧЕНО",
                        $"Уважаемый(ая) {name}, задача '{title}' просрочена на {daysOverdue} дн.");
                }
            }
        }
    }

    public class ConsoleNotificationService : INotificationService
    {
        public void SendEmail(string email, string subject, string body)
        {
            Console.WriteLine($"[Письмо] Кому: {email}");
            Console.WriteLine($"  Тема: {subject}");
            Console.WriteLine($"  Текст: {body}");
            Console.WriteLine(new string('-', 50));
        }
    }

    class Program
    {
        static void Main()
        {
            var notifier = new ConsoleNotificationService();
            var plugin = new DeadlineNotifierPlugin(notifier);

            var user1 = new User { Id = 1, FullName = "Иванов И.И.", Email = "ivanov@mail.ru", IsActive = true };
            var user2 = new User { Id = 2, FullName = "Петров П.П.", Email = "petrov@mail.ru", IsActive = true };
            var firedUser = new User { Id = 3, FullName = "Сидоров С.С.", Email = "sidorov@mail.ru", IsActive = false };
            var noEmailUser = new User { Id = 4, FullName = "Козлов К.К.", Email = "", IsActive = true };

            var tasks = new List<WorkTask>
    {
        new WorkTask { Id = 101, Title = "Отчёт по продажам", Deadline = new DateTime(2026, 12, 12), IsCompleted = false, Assignee = user1 },
        new WorkTask { Id = 102, Title = "Рефакторинг модуля", Deadline = new DateTime(2026, 12, 8), IsCompleted = false, Assignee = user2 },
        new WorkTask { Id = 103, Title = "Написать тесты", Deadline = new DateTime(2026, 12, 10), IsCompleted = true, Assignee = user1 },
        new WorkTask { Id = 104, Title = "Обновить документацию", Deadline = new DateTime(2026, 12, 9), IsCompleted = false, Assignee = firedUser },
        new WorkTask { Id = 105, Title = "Код-ревью", Deadline = new DateTime(2026, 12, 12), IsCompleted = false, Assignee = noEmailUser },
        new WorkTask { Id = 101, Title = "Отчёт по продажам (дубль)", Deadline = new DateTime(2026, 12, 12), IsCompleted = false, Assignee = user1 },
        new WorkTask { Id = 106, Title = "Исследование новых технологий", Deadline = null, IsCompleted = false, Assignee = user1 },
        null
    };

            Console.WriteLine("Список задач\n");
            foreach (var task in tasks)
            {
                if (task == null) continue;

                string deadlineStr = task.Deadline.HasValue ? task.Deadline.Value.ToString("dd.MM.yyyy") : "не указан";
                string status = task.IsCompleted ? "(завершена)" : "";
                string assignee = task.Assignee != null ? task.Assignee.FullName : "не назначен";
                string assigneeStatus = task.Assignee != null && !task.Assignee.IsActive ? " [уволен]" : "";
                string email = task.Assignee?.Email ?? "нет";

                Console.WriteLine($"  Id={task.Id} | {task.Title}");
                Console.WriteLine($"    Дедлайн: {deadlineStr} | Исполнитель: {assignee}{assigneeStatus} | Email: {email} | {status}");
                Console.WriteLine();
            }

            Console.WriteLine("Введите текущую дату в формате дд.мм.гггг (или Enter — сегодня):");
            string input = Console.ReadLine();

            DateTime currentDate;
            if (string.IsNullOrWhiteSpace(input))
            {
                currentDate = DateTime.Now.Date;
            }
            else if (!DateTime.TryParseExact(input, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out currentDate))
            {
                Console.WriteLine("Неверный формат даты. Используйте дд.мм.гггг");
                return;
            }

            Console.WriteLine($"\nТекущая дата: {currentDate:dd.MM.yyyy}\n");
            Console.WriteLine("Результаты обработки задач\n");

            plugin.ProcessTasks(tasks, currentDate);
        }
    }
}