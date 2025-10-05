using System;
using System.Collections.Generic;

namespace Interview
{
    // Code Review Challenge: Fix inconsistent naming conventions throughout this class
    // The code works but violates C# naming standards in multiple ways

    public class product_manager_before
    {
        private string product_name;
        private decimal Price;
        private int QUANTITY;
        private bool isavailable;

        public product_manager_before(string Name, decimal price, int qty)
        {
            product_name = Name;
            Price = price;
            QUANTITY = qty;
            isavailable = true;
        }

        public string get_product_name()
        {
            return product_name;
        }

        public void SetPrice(decimal NewPrice)
        {
            if (NewPrice >= 0)
            {
                Price = NewPrice;
            }
        }

        public int GetQUANTITY()
        {
            return QUANTITY;
        }

        public void update_quantity(int new_quantity)
        {
            QUANTITY = new_quantity;
        }

        public bool Check_Availability()
        {
            return isavailable && QUANTITY > 0;
        }

        public void toggleAvailability()
        {
            isavailable = !isavailable;
        }

        public decimal CalculateTotalValue()
        {
            return Price * QUANTITY;
        }
    }

    public class inventory_system
    {
        private List<product_manager> Products;
        private Dictionary<string, int> categorycount;

        public inventory_system()
        {
            Products = new List<product_manager>();
            categorycount = new Dictionary<string, int>();
        }

        public void add_product(product_manager Product)
        {
            Products.Add(Product);
        }

        public List<product_manager> Get_All_Products()
        {
            return Products;
        }

        public int GetTotalProductCount()
        {
            return Products.Count;
        }
    }
}
