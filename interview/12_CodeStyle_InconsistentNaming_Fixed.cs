using System;
using System.Collections.Generic;

namespace Interview
{
    // Fixed: Consistent C# naming conventions applied throughout
    // - Classes use PascalCase
    // - Private fields use _camelCase
    // - Methods use PascalCase
    // - Parameters use camelCase

    public class ProductManager
    {
        private string _productName;
        private decimal _price;
        private int _quantity;
        private bool _isAvailable;

        public ProductManager(string name, decimal price, int qty)
        {
            _productName = name;
            _price = price;
            _quantity = qty;
            _isAvailable = true;
        }

        public string GetProductName()
        {
            return _productName;
        }

        public void SetPrice(decimal newPrice)
        {
            if (newPrice >= 0)
            {
                _price = newPrice;
            }
        }

        public int GetQuantity()
        {
            return _quantity;
        }

        public void UpdateQuantity(int newQuantity)
        {
            _quantity = newQuantity;
        }

        public bool CheckAvailability()
        {
            return _isAvailable && _quantity > 0;
        }

        public void ToggleAvailability()
        {
            _isAvailable = !_isAvailable;
        }

        public decimal CalculateTotalValue()
        {
            return _price * _quantity;
        }
    }

    public class InventorySystem
    {
        private List<ProductManager> _products;
        private Dictionary<string, int> _categoryCount;

        public InventorySystem()
        {
            _products = new List<ProductManager>();
            _categoryCount = new Dictionary<string, int>();
        }

        public void AddProduct(ProductManager product)
        {
            _products.Add(product);
        }

        public List<ProductManager> GetAllProducts()
        {
            return _products;
        }

        public int GetTotalProductCount()
        {
            return _products.Count;
        }
    }
}
