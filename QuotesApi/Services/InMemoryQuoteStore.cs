using System.Collections.Concurrent;
using QuotesApi.Models;

namespace QuotesApi.Services;

public interface IQuoteStore
{
    IEnumerable<Quote> All();
    Quote? Get(int id);
    Quote Add(QuoteCreate create);
    bool Update(int id, QuoteCreate update);
    bool Delete(int id);
}

public class InMemoryQuoteStore : IQuoteStore
{
    private readonly ConcurrentDictionary<int, Quote> _quotes = new();
    private int _nextId = 0;

    public InMemoryQuoteStore()
    {
        // Seed a couple
        Add(new("Talk is cheap. Show me the code.", "Linus Torvalds"));
        Add(new("Programs must be written for people to read.", "Harold Abelson"));
    }

    public IEnumerable<Quote> All() => _quotes.Values.OrderBy(q => q.Id);
    public Quote? Get(int id) => _quotes.TryGetValue(id, out var q) ? q : null;

    public Quote Add(QuoteCreate create)
    {
        var id = Interlocked.Increment(ref _nextId);
        var q = new Quote(id, create.Text, create.Author, DateTime.UtcNow);
        _quotes[id] = q;
        return q;
    }

    public bool Update(int id, QuoteCreate update)
    {
        if (!_quotes.TryGetValue(id, out var old)) return false;
        _quotes[id] = old with { Text = update.Text, Author = update.Author };
        return true;
    }

    public bool Delete(int id) => _quotes.TryRemove(id, out _);
}
