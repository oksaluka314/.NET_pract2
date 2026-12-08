using System;
using System.Text;

class NegativeValueException : Exception
{
    public NegativeValueException() { }
    public NegativeValueException(string message) : base(message) { }
    public NegativeValueException(string message, Exception inner) : base(message, inner) { }
}

abstract class DeliveryMethod : IComparable<DeliveryMethod>
{
    private string _name = string.Empty;
    private double _ratePerKg;

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new NegativeValueException("Назва не може бути порожньою.");
            _name = value.Trim();
        }
    }

    public double RatePerKg
    {
        get => _ratePerKg;
        set
        {
            if (value < 0)
                throw new NegativeValueException("Ставка за кг не може бути від'ємною.");
            _ratePerKg = value;
        }
    }

    protected DeliveryMethod(string name, double ratePerKg)
    {
        Name = name;
        RatePerKg = ratePerKg;
    }

    public abstract double CalculateCost(double weightKg);

    public double ReferenceCost => CalculateCost(1);

    protected static void ValidateWeight(double weightKg)
    {
        if (weightKg < 0)
            throw new NegativeValueException("Вага посилки не може бути від'ємною.");
    }

    public int CompareTo(DeliveryMethod? other)
    {
        if (other is null) return 1;
        return ReferenceCost.CompareTo(other.ReferenceCost);
    }

    public virtual void PrintInfo() =>
        Console.WriteLine($"{Name,-20} ставка = {RatePerKg:F2} за кг | вартість за 1 кг = {ReferenceCost:F2}");
}

class StandardDelivery : DeliveryMethod
{
    public StandardDelivery(string name, double ratePerKg) : base(name, ratePerKg) { }

    public override double CalculateCost(double weightKg)
    {
        ValidateWeight(weightKg);
        return weightKg * RatePerKg;
    }

    public override void PrintInfo()
    {
        Console.Write("[Стандарт] ");
        base.PrintInfo();
    }
}

class ExpressDelivery : DeliveryMethod
{
    private double _speedMultiplier;
    private double _surcharge;

    public double SpeedMultiplier
    {
        get => _speedMultiplier;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(SpeedMultiplier), "Коефіцієнт швидкості має бути додатним.");
            _speedMultiplier = value;
        }
    }

    public double Surcharge
    {
        get => _surcharge;
        set
        {
            if (value < 0)
                throw new NegativeValueException("Надбавка не може бути від'ємною.");
            _surcharge = value;
        }
    }

    public ExpressDelivery(string name, double ratePerKg, double speedMultiplier, double surcharge)
        : base(name, ratePerKg)
    {
        SpeedMultiplier = speedMultiplier;
        Surcharge = surcharge;
    }

    public override double CalculateCost(double weightKg)
    {
        ValidateWeight(weightKg);
        return weightKg * RatePerKg * SpeedMultiplier + Surcharge;
    }

    public override void PrintInfo()
    {
        Console.Write("[Експрес]  ");
        base.PrintInfo();
        Console.WriteLine($"{"",-11}коеф. швидкості = {SpeedMultiplier:F2}, надбавка = {Surcharge:F2}");
    }
}

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.Unicode;

        List<DeliveryMethod> methods = new()
        {
            new StandardDelivery("Звичайна пошта", 20),
            new ExpressDelivery("Експрес-кур'єр", 35, 1.5, 50),
            new StandardDelivery("Самовивіз", 10)
        };

        bool isRunning = true;

        while (isRunning)
        {
            Console.WriteLine("\n=== Меню ===");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Додати спосіб доставки");
            Console.WriteLine("3. Розрахувати вартість доставки");
            Console.WriteLine("4. Показати всі способи доставки");
            Console.WriteLine("5. Відсортувати від найдешевшого до найдорожчого");

            int choice = ReadInt("Ваш вибір: ", 1, 5);

            isRunning = choice switch
            {
                1 => false,
                2 => HandleAdd(methods),
                3 => HandleCalculate(methods),
                4 => HandleShowAll(methods),
                5 => HandleSort(methods),
                _ => true
            };
        }

        Console.WriteLine("Роботу завершено.");
    }


    static bool HandleAdd(List<DeliveryMethod> methods)
    {
        Console.WriteLine("Тип: 1 - стандартна, 2 - експрес");
        int type = ReadInt("Оберіть тип: ", 1, 2);

        try
        {
            string name = ReadString("Назва: ");
            double rate = ReadDouble("Ставка за кг: ");

            if (type == 1)
            {
                methods.Add(new StandardDelivery(name, rate));
            }
            else
            {
                double multiplier = ReadDouble("Коефіцієнт швидкості (>0): ");
                double surcharge = ReadDouble("Надбавка: ");
                methods.Add(new ExpressDelivery(name, rate, multiplier, surcharge));
            }

            Console.WriteLine("Спосіб доставки додано.");
        }
        catch (NegativeValueException ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"Помилка параметра: {ex.Message}");
        }

        return true;
    }

    static bool HandleCalculate(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
        {
            Console.WriteLine("Немає даних.");
            return true;
        }

        PrintNumbered(methods);
        int index = ReadInt("Оберіть номер способу: ", 1, methods.Count) - 1;

        try
        {
            double weight = ReadDouble("Вага посилки (кг): ");
            double cost = methods[index].CalculateCost(weight);
            Console.WriteLine($"Вартість доставки «{methods[index].Name}» для {weight:F2} кг: {cost:F2}");
        }
        catch (NegativeValueException ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }

        return true;
    }

    static bool HandleShowAll(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
        {
            Console.WriteLine("Немає даних.");
            return true;
        }

        // Поліморфізм: виклик virtual/override-методу через базовий тип
        foreach (DeliveryMethod method in methods)
        {
            method.PrintInfo();
        }

        return true;
    }

    static bool HandleSort(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
        {
            Console.WriteLine("Немає даних.");
            return true;
        }

        methods.Sort();
        Console.WriteLine("Відсортовано за вартістю для 1 кг (від найдешевшого):");
        PrintNumbered(methods);

        return true;
    }

    static void PrintNumbered(List<DeliveryMethod> methods)
    {
        for (int i = 0; i < methods.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {methods[i].Name} (за 1 кг: {methods[i].ReferenceCost:F2})");
        }
    }


    static string ReadString(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? string.Empty;
    }

    static double ReadDouble(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (double.TryParse(input, out double value))
            {
                return value;
            }

            Console.WriteLine("Некоректне значення. Введіть число.");
        }
    }

    static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Некоректне значення. Введіть ціле число від {min} до {max}.");
        }
    }
}