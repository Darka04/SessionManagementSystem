using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace SessionManagementSystem
{
    public class SessionInfo// Класс для хранения информации о сессии
    {
        public string UserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastActivity { get; set; }
        public bool IsActive { get; set; }

        public SessionInfo(string userId)
        { UserId = userId;
            CreatedAt = DateTime.Now;
            LastActivity = DateTime.Now;
            IsActive = true;
        }
    }
    public class SessionContext// Паттерн Singleton для управления сессиями
    { private static SessionContext _instance;
        private static readonly object _lock = new object();
        private Dictionary<string, SessionInfo> _sessions;
        private SessionContext()
        { _sessions = new Dictionary<string, SessionInfo>();
            Console.WriteLine("[INFO] SessionContext инициализирован");
        } public static SessionContext Instance
        { get
            { if (_instance == null)
                { lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new SessionContext();
                        }
                    }
                } return _instance;
            }
        }
        public void BeginSession(string userId) // начать новую сессию
        {
            lock (_lock)
            { if (_sessions.ContainsKey(userId))
                {
                    Console.WriteLine($"[WARNING] Сессия для {userId} уже существует");
                    return;
                }
                var session = new SessionInfo(userId);
                _sessions.Add(userId, session);
                Console.WriteLine($"[SUCCESS] Сессия создана для {userId}");
            }
        }
        public void TerminateSession(string userId) // завершить сессию
        { lock (_lock)
            { if (_sessions.ContainsKey(userId))
                {
                    _sessions[userId].IsActive = false;
                    _sessions.Remove(userId);
                    Console.WriteLine($"[SUCCESS] Сессия завершена для {userId}");
                }
                else
                {
                    Console.WriteLine($"[ERROR] Сессия для {userId} не найдена");
                }
            }
        }
        public void TouchSession(string userId)
        { lock (_lock)
            { if (_sessions.ContainsKey(userId))
                {
                    _sessions[userId].LastActivity = DateTime.Now;
                    Console.WriteLine($"[INFO] Активность обновлена для {userId}");
                }
                else
                {
                    Console.WriteLine($"[ERROR] Сессия для {userId} не найдена");
                }
            }
        }
        public SessionInfo GetSessionState(string userId)
        {
            lock (_lock)
            { if (_sessions.ContainsKey(userId))
                {
                    return _sessions[userId];
                }
                return null;
            }
        }
        public void CleanupInactiveSessions(int timeoutMinutes)
        { lock (_lock)
            {
                var now = DateTime.Now;
                var toRemove = _sessions
                    .Where(s => (now - s.Value.LastActivity).TotalMinutes > timeoutMinutes)
                    .Select(s => s.Key)
                    .ToList();

                foreach (var userId in toRemove)
                {
                    _sessions.Remove(userId);
                    Console.WriteLine($"[CLEANUP] Удалена неактивная сессия {userId}");
                }

                Console.WriteLine($"[INFO] Очистка завершена. Удалено сессий: {toRemove.Count}");
            }
        }
        public void ShowActiveSessions()
        { lock (_lock)
            { Console.WriteLine("\n=== Активные сессии ===");
                if (_sessions.Count == 0)
                {
                    Console.WriteLine("Нет активных сессий");
                }
                else
                {
                    foreach (var session in _sessions)
                    {
                        Console.WriteLine($"User: {session.Key}, Создана: {session.Value.CreatedAt:HH:mm:ss}, " +
                                        $"Последняя активность: {session.Value.LastActivity:HH:mm:ss}");
                    }
                }
                Console.WriteLine("=====================\n");
            }
        }
    }
    class Program    // демонстрация работы системы
    {
        static void Main(string[] args)
        { Console.WriteLine("=== Система управления сессиями (Паттерн Singleton) ===\n");
            
            var sessionManager = SessionContext.Instance;
            
            Console.WriteLine("--- Создание сессий ---");
            sessionManager.BeginSession("user001");
            sessionManager.BeginSession("user002");
            sessionManager.BeginSession("user003");
            
            sessionManager.BeginSession("user001");//  дубликат
            
            sessionManager.ShowActiveSessions();
            
            Console.WriteLine("--- Обновление активности ---");
            sessionManager.TouchSession("user001");
            Thread.Sleep(1000);
            sessionManager.TouchSession("user002");
            
            Console.WriteLine("\n--- Проверка состояния сессии ---");
            var userSession = sessionManager.GetSessionState("user001");
            if (userSession != null)
            {
                Console.WriteLine($"Сессия user001: Активна={userSession.IsActive}, " +
                                $"Создана={userSession.CreatedAt:HH:mm:ss}");
            }
            Console.WriteLine("\n--- Проверка Singleton ---");
            var anotherReference = SessionContext.Instance;
            Console.WriteLine($"sessionManager == anotherReference: {sessionManager == anotherReference}");
            Console.WriteLine("Оба объекта указывают на один экземпляр!");
            
            Console.WriteLine("\n--- Симуляция работы разных компонентов ---");
            SimulateWebRequest("user001");
            SimulateMiddleware("user002");
            SimulateBackgroundService();
            
            Console.WriteLine("\n Завершение сессии.......");
            sessionManager.TerminateSession("user003");
            sessionManager.ShowActiveSessions();
            
            Console.WriteLine("--- Очистка неактивных сессий (таймаут 0 минут для демо) ---");
            Thread.Sleep(2000);
            sessionManager.CleanupInactiveSessions(0);
            sessionManager.ShowActiveSessions();

            Console.WriteLine("\nНажми любую клавишу для выхода...");
            Console.ReadKey();
        }
        static void SimulateWebRequest(string userId)
        { Console.WriteLine($"[WebRequest] Обработка запроса для {userId}");
            SessionContext.Instance.TouchSession(userId);
        }
        static void SimulateMiddleware(string userId)
        { Console.WriteLine($"[Middleware] Проверка авторизации {userId}");
            var session = SessionContext.Instance.GetSessionState(userId);
            if (session != null)
            {
                Console.WriteLine($"[Middleware] Пользователь {userId} авторизован");
            }
        }
        static void SimulateBackgroundService()
        { Console.WriteLine("[BackgroundService] Проверка активных сессий");
            SessionContext.Instance.ShowActiveSessions();
        }
    }
}
