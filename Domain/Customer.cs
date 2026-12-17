namespace OrderProcessor.Domain;

public enum CustomerType
{
    Regular,
    Preferred
}

public sealed class Customer
{
    public int Id { get; init; }
    public string Name { get; set; } = string.Empty;
    public CustomerType CustomerType { get; set; }
}
