using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace ConsoleApplication1
{
    public enum Coins
    {
        one = 1,
        two = 2,
        five = 5,
        ten = 10
    }

    public class Product
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int Quantity  { get; set; }

        public Product(string id, string name, decimal price, int quantity)
        {
            Id = id;
            Name = name;
            Price = price;
            Quantity = quantity;
        }
        
    }

    public class CashRegister
    {
        public Dictionary<Coins, int> QuantityOfCoins { get; set; } = new  Dictionary<Coins, int>(); 

        public CashRegister(Dictionary<Coins, int> quantityOfCoins)
        {
            QuantityOfCoins = quantityOfCoins;
        }

        public CashRegister()
        {
            foreach (Coins coin in Enum.GetValues(typeof(Coins)))
            {
                QuantityOfCoins[coin] = 0;
            }
        }

        public int this[Coins coin]
        {
            get { return QuantityOfCoins[coin]; }
            set { QuantityOfCoins[coin] = value; }
        }

        public CashRegister Add(Coins coin, int count = 1)
        {
            this[coin]  += count;
            return this;
        }

        public decimal GetTotal()
        {
            decimal total = 0;
            foreach (var kv in QuantityOfCoins)
                total += (int)kv.Key * kv.Value; 
            return total;
        }
        public void Clear()
        {
            foreach (Coins coin in Enum.GetValues(typeof(Coins)))
                QuantityOfCoins[coin] = 0;
        }

        public Dictionary<Coins, int> SnapshotNonZero()
        {
            var copy = new Dictionary<Coins, int>();
            foreach (var kv in QuantityOfCoins)
                if (kv.Value > 0)
                    copy[kv.Key] = kv.Value;
            return copy;
        }

        public CashRegister Clone()
        {
            return new CashRegister(new Dictionary<Coins, int>(QuantityOfCoins));
        }



        
    }

    public class Inventory
    {
        public Dictionary<string, Product> QuantityOfProducts = new Dictionary<string, Product>();


        public Inventory() {}
        public Inventory(Dictionary<string, Product> products)
        {
            QuantityOfProducts = new Dictionary<string, Product>(products);
        }

        public void ListOfProducts()
        {
            foreach (var kv in QuantityOfProducts)
            {
                var p = kv.Value;
                Console.WriteLine($"{p.Id}: {p.Name} – {p.Price}р (осталось {p.Quantity})");
            }
        }

        public Product GetById(string id)
        {
            try
            {
                return QuantityOfProducts[id];
            }
            catch (KeyNotFoundException)
            {
                throw new KeyNotFoundException("Product not found");

            }
        }

        public void Restock(string id, int amount)
        {
            Product product = GetById(id);
            product.Quantity += amount;
            return;
        }

        public void SetPrice(string id, decimal price)
        {
            Product product = GetById(id);
            product.Price = price;
        }

    }

    public enum TransactionState
    {
        Stat,
        Inserting,
        Selected,
        Refunding,
    }
    
    
    public class Transaction
    {
        public CashRegister InsertedCoins { get; } = new CashRegister();
        public string SelectedProductId { get; private set; }
        public TransactionState State { get; private set; } = TransactionState.Stat;
        public decimal AmountInserted() => InsertedCoins.GetTotal();

        public void InsertCoin(Coins coin)
        {
            InsertedCoins.Add(coin, 1);
            State = TransactionState.Inserting;
        }

        public void SelectedProduct(string id)
        {
            SelectedProductId = id;
            State = TransactionState.Selected;
        }
        
        public void Clear()
        {
            InsertedCoins.Clear();        
            SelectedProductId = null;     
            State = TransactionState.Stat;
        }
        
        public Dictionary<Coins, int> Refund()
        {
            var refund = InsertedCoins.SnapshotNonZero();
            State = TransactionState.Refunding;
            Clear();
            return refund;
        }
    }

    public class VendingMachine
    {
        public Inventory Inventory { get; }
        public CashRegister CashBox { get; }
        public Transaction CurrentTransaction { get; set;}
        public bool IsAdminMode { get; set; }
        public string AdminPassword  { get; set; }
        
        
        public VendingMachine(Inventory inventory = null, CashRegister cashBox = null, string adminPassword = "1111")
        {
            Inventory = inventory ?? new Inventory();
            CashBox = cashBox ?? new CashRegister();
            CurrentTransaction = new Transaction();
            IsAdminMode = false;
            AdminPassword = adminPassword;
        }

        public void InsertCoin(Coins coin)
        {
            CurrentTransaction.InsertCoin(coin);
        }
        public void ShowProduct()
        {
            Inventory.ListOfProducts();
        }

        
        public decimal GetInsertedAmount() => CurrentTransaction.AmountInserted();

        public void ShowInserted()
        {
            Console.WriteLine($"Внесено: {GetInsertedAmount():0} р");
        }

        public bool GiveChange(int amount, CashRegister source, out Dictionary<Coins, int> changeBundle)
        {
            changeBundle = new Dictionary<Coins, int>();
            if (amount <= 0) return true;

            if (source.GetTotal() < amount) return false; 

            var avail = new Dictionary<Coins, int>(source.QuantityOfCoins);
            var denoms = new[] { Coins.ten, Coins.five, Coins.two, Coins.one };

            foreach (var denom in denoms)
            {
                if (amount == 0) break;

                int value = (int)denom;
                avail.TryGetValue(denom, out var have);
                if (have <= 0 || value > amount) continue;

                int need = amount / value;
                int take = Math.Min(need, have);
                if (take <= 0) continue;

                changeBundle[denom] = take;
                amount -= take * value;
                avail[denom] = have - take;
            }

            if (amount == 0) return true;

            changeBundle.Clear();
            return false;
        }

        
        public void SelectPurchaseProduct(string productId)
        {
            CurrentTransaction.SelectedProduct(productId);
        }
        public bool Purchase()
        {
            if (string.IsNullOrEmpty(CurrentTransaction.SelectedProductId))
            {
                Console.WriteLine("Сначала выберите товар.");
                return false;
            }

            var id = CurrentTransaction.SelectedProductId;
            var product = Inventory.GetById(id);
            
            
            if (product.Quantity <= 0)
            {
                Console.WriteLine($"Товар \"{product.Name}\" закончился.");
                return false;
            }

            decimal inserted = CurrentTransaction.AmountInserted();
            if (inserted < product.Price)
            {
                Console.WriteLine($"Недостаточно средств. Внесено: {inserted:0}, цена: {product.Price:0}. " +
                                  $"Не хватает: {(product.Price - inserted):0}.");
                return false;
            }

            decimal changeDecimal = inserted - product.Price;

            var shadow = CashBox.Clone();
            foreach (var kv in CurrentTransaction.InsertedCoins.QuantityOfCoins)
                shadow[kv.Key] = shadow[kv.Key] + kv.Value;

            Dictionary<Coins,int> changeBundle = new Dictionary<Coins,int>();
            int changeInt = (int)Math.Round(changeDecimal, MidpointRounding.AwayFromZero);

            if (changeInt > 0)
            {
                if (!GiveChange(changeInt, shadow, out changeBundle))
                {
                    Console.WriteLine("Невозможно выдать сдачу из доступных монет. Операция отменена.");
                    var refund = CurrentTransaction.Refund(); // авто-рефанд
                    return false;
                }
            }

            product.Quantity--;

            foreach (var kv in CurrentTransaction.InsertedCoins.QuantityOfCoins)
                if (kv.Value > 0)
                    CashBox[kv.Key] = CashBox[kv.Key] + kv.Value;

            if (changeInt > 0)
            {
                foreach (var kv in changeBundle)
                    CashBox[kv.Key] = CashBox[kv.Key] - kv.Value;
            }

            CurrentTransaction.Clear();

            Console.WriteLine($"Покупка успешна: {product.Name}. Сдача: {changeInt:0}.");
            return true;
        }
        
        public void Calncel()
        {
            Console.WriteLine("Отмена операции");
            CurrentTransaction.Refund();
            CurrentTransaction.Clear();
        }

        public bool EnterAdmin(string password)
        {
            if (password == AdminPassword)
            {
                IsAdminMode = true;
                return true;
            }
            return false;
        }

        public bool ExitAdmin()
        {
            IsAdminMode = false;
            return true;
        }

        private void OnlyForAdmin()
        {
            if (!IsAdminMode)
            {
                throw new InvalidOperationException("Для этого действие нужен код доступа");
            }
        }

        public void AddProduct(Product product)
        {
            OnlyForAdmin();
            Inventory.QuantityOfProducts[product.Id] = product;
            
        }

        public void Restock(string id, int amount)
        {
            OnlyForAdmin();
            Inventory.Restock(id, amount);
            
        }

        public void SetPrice(string id, decimal price)
        {
            OnlyForAdmin();
            Inventory.SetPrice(id, price);
            
        }

        public void RefillCoins(Dictionary<Coins, int> bundle)
        {
            OnlyForAdmin();
            foreach (var kv in bundle)
            {
                CashBox[kv.Key] = CashBox[kv.Key] + Math.Max(0, kv.Value);
            }
            
        }

        public decimal CollectCoins(out Dictionary<Coins,int> withdrawn)
        {
            OnlyForAdmin();
            withdrawn = new Dictionary<Coins, int>();
            decimal total = 0;

            foreach (Coins c in Enum.GetValues(typeof(Coins)))
            {
                int have =  CashBox[c];
                if (have <= 0)
                {
                    continue;
                }
                withdrawn[c] = have;
                CashBox[c] = 0;
                total += (int)c * have;
                
            }

            return total;

        }
        
        
        public void ShowCashBox()
        {
            OnlyForAdmin();
            Console.WriteLine("Касса (номинал × шт):");
         
            foreach (var kv in CashBox.QuantityOfCoins)
                Console.WriteLine($"{(int)kv.Key}₽ × {kv.Value}");
            Console.WriteLine($"Итого: {CashBox.GetTotal():0}₽");
        }
        


    }

    class Program
    {
        static void Main(string[] args)
        {
            var inv = new Inventory(new Dictionary<string, Product>
            {
                { "A1", new Product("A1", "Вода", 50, 3) },
                
            });
            var box = new CashRegister();
            foreach (Coins c in Enum.GetValues(typeof(Coins))) box[c] = 5; 

            var vm = new VendingMachine(inv, box, adminPassword: "1234");

            Loop(vm);
        }

        static void Loop(VendingMachine vm)
        {
           
            while (true)
            {
                Console.Clear();
                ShowStatus(vm);

                if (!vm.IsAdminMode) ShowUserMenu();
                else ShowAdminMenu();

                Console.Write("> ");
                int choice = ReadInt(0, 9);

                if (!vm.IsAdminMode)
                {
                    switch (choice)
                    {
                        case 0: return;
                        
                        case 1:
                            
                            vm.ShowProduct();
                            Pause(); break;
                        
                        case 2:
                            var coin = ReadCoin();
                            vm.InsertCoin(coin);
                            Console.WriteLine($"Внесено: {vm.CurrentTransaction.AmountInserted():0}₽");
                            Pause(); break;
                        
                        case 3:
                            Console.Write("ID товара: ");
                            var id = Console.ReadLine();
                            vm.SelectPurchaseProduct(id);
                            Console.WriteLine($"Выбрано: {id}");
                            Pause(); break;
                        
                        case 4:
                            
                            vm.Purchase();
                            Pause(); break;
                        
                        case 5:
                            var refund = vm.CurrentTransaction.Refund();
                            PrintBundle("Возврат", refund);
                            Pause(); break;
                        
                        case 9:
                            Console.Write("Пароль админа: ");
                            var pw = Console.ReadLine();
                            Console.WriteLine(vm.EnterAdmin(pw) ? "Админ-режим включен." : "Неверный пароль.");
                            Pause(); break;
                        
                        default:
                            Console.WriteLine("Нет такого пункта.");
                            Pause(); break;
                    }
                }
                else 
                {
                    switch (choice)
                    {
                        case 0: return;
                        
                        case 1:
                            Console.Write("Новый ID: "); var nid = Console.ReadLine();
                            Console.Write("Название: "); var name = Console.ReadLine();
                            Console.Write("Цена: "); var price = ReadDecimal(1);
                            Console.Write("Количество: "); var qty = ReadInt(0, 1000000);
                            try { vm.AddProduct(new Product(nid, name, price, qty)); Console.WriteLine("Товар добавлен."); }
                            catch (Exception ex) { Console.WriteLine(ex.Message); }
                            Pause(); break;
                        
                        case 2:
                            Console.Write("ID: "); var rid = Console.ReadLine();
                            Console.Write("Добавить шт: "); var add = ReadInt(1, 1000000);
                            try { vm.Restock(rid, add); Console.WriteLine("Пополнено."); }
                            catch (Exception ex) { Console.WriteLine(ex.Message); }
                            Pause(); break;
                        
                        case 3:
                            Console.Write("ID: "); var pid = Console.ReadLine();
                            Console.Write("Новая цена: "); var nprice = ReadDecimal(1);
                            try { vm.SetPrice(pid, nprice); Console.WriteLine("Цена изменена."); }
                            catch (Exception ex) { Console.WriteLine(ex.Message); }
                            Pause(); break;
                        
                        case 4:
                            var bundle = ReadBundle();
                            try { vm.RefillCoins(bundle); Console.WriteLine("Монеты пополнены."); }
                            catch (Exception ex) { Console.WriteLine(ex.Message); }
                            Pause(); break;
                        
                        case 5:
                            var total = vm.CollectCoins(out var taken);
                            Console.WriteLine($"Снято на сумму: {total:0}₽");
                            PrintBundle("Снятые монеты", taken);
                            Pause(); break;
                        
                        case 6:
                            vm.ShowCashBox();
                            Pause(); break;
                        
                        case 9:
                            vm.ExitAdmin();
                            Console.WriteLine("Админ-режим выключен.");
                            Pause(); break;
                        
                        default:
                            Console.WriteLine("Нет такого пункта.");
                            Pause(); break;
                    }
                }
            }
        }

        static void ShowStatus(VendingMachine vm)
        {
            var inserted = vm.CurrentTransaction?.AmountInserted() ?? 0m;
            
            var selId = vm.CurrentTransaction?.SelectedProductId;
            string selText = "-";
            
            
            if (!string.IsNullOrEmpty(selId))
            {
                try
                {
                    var p = vm.Inventory.GetById(selId);
                    selText = $"{p.Id} ({p.Name}, {p.Price:0}₽)";
                }
                
                catch { selText = selId; }
            }

            
            Console.WriteLine(vm.IsAdminMode ? "=== Режим: АДМИН ===" : "=== Режим: ПОЛЬЗОВАТЕЛЬ ===");
            Console.WriteLine($"Внесено: {inserted:0}₽ | Выбрано: {selText}");
            Console.WriteLine();
        }

        static void ShowUserMenu()
        {
            Console.WriteLine("1. Показать товары");
            Console.WriteLine("2. Внести монету (1/2/5/10)");
            Console.WriteLine("3. Выбрать товар (ID)");
            Console.WriteLine("4. Купить");
            Console.WriteLine("5. Отменить операцию (вернуть монеты)");
            Console.WriteLine("9. Войти как админ");
            Console.WriteLine("0. Выход");
        }

        static void ShowAdminMenu()
        {
            Console.WriteLine("1. Добавить товар");
            Console.WriteLine("2. Пополнить товар");
            Console.WriteLine("3. Изменить цену");
            Console.WriteLine("4. Пополнить монеты");
            Console.WriteLine("5. Собрать деньги (без резерва)");
            Console.WriteLine("6. Показать банк монет");
            Console.WriteLine("9. Выйти из админ-режима");
            Console.WriteLine("0. Выход");
        }

        static int ReadInt(int min, int max)
        {
            while (true)
            {
                var s = Console.ReadLine();
                if (int.TryParse(s, out var v) && v >= min && v <= max) return v;
                Console.Write($"Введите число [{min}..{max}]: ");
            }
        }

        static decimal ReadDecimal(decimal min)
        {
            while (true)
            {
                var s = Console.ReadLine();
                if (decimal.TryParse(s, out var v) && v >= min) return v;
                Console.Write($"Введите число ≥ {min}: ");
            }
        }

        static Coins ReadCoin()
        {
            while (true)
            {
                Console.Write("Монета (1/2/5/10): ");
                var s = Console.ReadLine();
                if (int.TryParse(s, out var r) && (r == 1 || r == 2 || r == 5 || r == 10))
                    return (Coins)r;
            }
        }

        static Dictionary<Coins, int> ReadBundle()
        {
            var b = new Dictionary<Coins, int>();
            
            foreach (Coins c in new[] { Coins.one, Coins.two, Coins.five, Coins.ten })
            {
                Console.Write($"Сколько монет по {(int)c}₽ добавить: ");
                var n = ReadInt(0, 1_000_000);
                if (n > 0) b[c] = n;
            }
            return b;
        }

        static void PrintBundle(string title, Dictionary<Coins, int> bundle)
        {
            Console.WriteLine(title + ":");
            
            
            if (bundle == null || bundle.Count == 0) { Console.WriteLine("(пусто)"); return; }
            
            foreach (var kv in bundle)
                Console.WriteLine($"{(int)kv.Key}₽ × {kv.Value}");
        }

        static void Pause()
        {
            Console.WriteLine("\nНажмите Enter, чтобы продолжить...");
            Console.ReadLine();
        }
    }
}
    
    
    




