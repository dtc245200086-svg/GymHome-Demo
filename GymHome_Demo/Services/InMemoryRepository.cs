using System.Collections.Generic;
using System.Linq;
using GymHome_Demo.Models;

namespace GymHome_Demo.Services
{
    public static class InMemoryRepository
    {
        private static readonly List<Member> _members = new();
        private static decimal _balance = 0m;
        private static readonly List<Models.Payment> _payments = new();
        private static readonly List<Models.Notification> _notifications = new();
        private static int _nextPaymentId = 1;
        private static int _nextNotificationId = 1;
        private static int _nextId = 1;
        private static readonly object _lock = new();

        static InMemoryRepository()
        {
            // Seed with sample data
            Add(new Member { FullName = "Nguyen Van A", Email = "a@example.com", Phone = "0123456789", Tier = "Premium", MembershipDuration = "Month" });
            Add(new Member { FullName = "Tran Thi B", Email = "b@example.com", Phone = "0987654321", Tier = "Standard", MembershipDuration = "Month" });
        }

        public static IEnumerable<Member> GetAll()
        {
            lock (_lock)
            {
                return _members.Select(m => m).ToList();
            }
        }

        public static Member? GetById(int id)
        {
            lock (_lock)
            {
                return _members.FirstOrDefault(m => m.Id == id);
            }
        }

        public static Member? GetByAccountUsername(string username)
        {
            lock (_lock)
            {
                return _members.FirstOrDefault(m => !string.IsNullOrEmpty(m.AccountUsername) && m.AccountUsername == username);
            }
        }

        public static Member Add(Member member)
        {
            lock (_lock)
            {
                member.Id = _nextId++;
                _members.Add(member);
                return member;
            }
        }

        public static decimal GetBalance()
        {
            lock (_lock)
            {
                return _balance;
            }
        }

        public static void AddToBalance(decimal amount)
        {
            lock (_lock)
            {
                _balance += amount;
            }
        }

        public static Models.Payment AddPayment(Models.Payment p)
        {
            lock (_lock)
            {
                p.Id = _nextPaymentId++;
                p.CreatedAt = System.DateTime.UtcNow;
                _payments.Add(p);
                return p;
            }
        }

        public static IEnumerable<Models.Payment> GetPaymentsForMember(int memberId)
        {
            lock (_lock)
            {
                return _payments.Where(x => x.MemberId == memberId).ToList();
            }
        }

        public static IEnumerable<Models.Payment> GetAllPayments()
        {
            lock (_lock)
            {
                return _payments.ToList();
            }
        }

        public static Models.Notification AddNotification(Models.Notification n)
        {
            lock (_lock)
            {
                n.Id = _nextNotificationId++;
                n.CreatedAt = System.DateTime.UtcNow;
                _notifications.Add(n);
                return n;
            }
        }

        public static IEnumerable<Models.Notification> GetNotificationsForMember(int? memberId = null)
        {
            lock (_lock)
            {
                if (memberId.HasValue)
                    return _notifications.Where(x => x.MemberId == null || x.MemberId == memberId.Value).OrderByDescending(x => x.CreatedAt).ToList();
                return _notifications.OrderByDescending(x => x.CreatedAt).ToList();
            }
        }

        public static int GetUnreadCount(int? memberId = null)
        {
            lock (_lock)
            {
                return _notifications.Count(x => !x.IsRead && (memberId == null || x.MemberId == null || x.MemberId == memberId));
            }
        }

        public static void MarkNotificationRead(int id)
        {
            lock (_lock)
            {
                var n = _notifications.FirstOrDefault(x => x.Id == id);
                if (n != null) n.IsRead = true;
            }
        }

        public static bool ActivatePackage(int memberId, string packageName, int sessions = 0)
        {
            lock (_lock)
            {
                var m = _members.FirstOrDefault(x => x.Id == memberId);
                if (m == null) return false;
                m.PackageName = packageName;
                m.SessionsRemaining = sessions;
                m.JoinDate = System.DateTime.UtcNow;
                return true;
            }
        }

        public static void Update(Member member)
        {
            lock (_lock)
            {
                var idx = _members.FindIndex(m => m.Id == member.Id);
                if (idx >= 0) _members[idx] = member;
            }
        }

        public static void Remove(int id)
        {
            lock (_lock)
            {
                _members.RemoveAll(m => m.Id == id);
            }
        }
    }
}
