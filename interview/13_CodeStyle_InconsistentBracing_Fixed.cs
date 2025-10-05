using System;
using System.Collections.Generic;
using System.Linq;

namespace Interview
{
    // Fixed: Consistent Allman style bracing throughout
    // - Opening braces always on new line
    // - Single-line if statements now have braces
    // - Consistent formatting across all methods

    public class OrderProcessor
    {
        private List<Order> orders;
        private decimal taxRate;

        public OrderProcessor()
        {
            orders = new List<Order>();
            taxRate = 0.08m;
        }

        public void AddOrder(Order order)
        {
            if (order == null)
            {
                throw new ArgumentNullException(nameof(order));
            }

            orders.Add(order);
        }

        public decimal CalculateTotal(Order order)
        {
            decimal subtotal = order.Amount;
            decimal tax = subtotal * taxRate;
            return subtotal + tax;
        }

        public bool ProcessOrder(int orderId)
        {
            var order = orders.FirstOrDefault(o => o.Id == orderId);
            if (order == null)
            {
                return false;
            }

            if (order.Status == OrderStatus.Pending)
            {
                order.Status = OrderStatus.Processing;
                return true;
            }
            else
            {
                return false;
            }
        }

        public void CancelOrder(int orderId)
        {
            var order = orders.FirstOrDefault(o => o.Id == orderId);
            if (order != null)
            {
                order.Status = OrderStatus.Cancelled;
            }
        }

        public List<Order> GetOrdersByStatus(OrderStatus status)
        {
            var result = new List<Order>();
            foreach (var order in orders)
            {
                if (order.Status == status)
                {
                    result.Add(order);
                }
            }
            return result;
        }

        public void ApplyDiscount(Order order, decimal discountPercent)
        {
            if (discountPercent < 0 || discountPercent > 100)
            {
                throw new ArgumentException("Discount must be between 0 and 100");
            }

            order.Amount -= order.Amount * (discountPercent / 100);
        }

        public string GetOrderSummary(int orderId)
        {
            var order = orders.FirstOrDefault(o => o.Id == orderId);
            if (order == null)
            {
                return "Order not found";
            }

            return $"Order #{order.Id}: {order.Amount:C} - {order.Status}";
        }
    }

    public class Order
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public OrderStatus Status { get; set; }
    }

    public enum OrderStatus
    {
        Pending,
        Processing,
        Completed,
        Cancelled
    }
}
