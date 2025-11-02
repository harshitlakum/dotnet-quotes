namespace QuotesApi.Models;

public record Quote(int Id, string Text, string Author, DateTime CreatedUtc);
public record QuoteCreate(string Text, string Author);
