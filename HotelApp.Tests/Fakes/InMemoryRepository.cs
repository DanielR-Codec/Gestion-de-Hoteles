using HotelApp.BL.Abstractions;

namespace HotelApp.Tests.Fakes
{
    public class InMemoryRepository<T> : IBaseRepository<T> where T : class
    {
        private readonly Func<T, int> _getId;
        private readonly Action<T, int> _setId;

        public InMemoryRepository(Func<T, int> getId, Action<T, int> setId)
        {
            _getId = getId;
            _setId = setId;
        }

        public List<T> Items { get; } = new();

        public Task<IEnumerable<T>> GetAllAsync() => Task.FromResult<IEnumerable<T>>(Items.ToList());

        public Task<T> GetByIdAsync(int id) => Task.FromResult(Items.FirstOrDefault(i => _getId(i) == id)!);

        public Task<bool> ExistsAsync(int id) => Task.FromResult(Items.Any(i => _getId(i) == id));

        public Task AddAsync(T entity)
        {
            if (_getId(entity) == 0)
                _setId(entity, Items.Count == 0 ? 1 : Items.Max(_getId) + 1);

            Items.Add(entity);
            return Task.CompletedTask;
        }

        public void Update(T entity)
        {
        }

        public void Remove(T entity) => Items.Remove(entity);
    }
}
