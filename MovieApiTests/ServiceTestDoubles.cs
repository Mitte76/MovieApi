using MovieCore.DomainContracts;
using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieApiTests;

internal sealed class ServiceTestUnitOfWork : IUnitOfWork
{
    public TestMovieRepository MovieRepository { get; } = new();
    public TestActorRepository ActorRepository { get; } = new();
    public TestReviewRepository ReviewRepository { get; } = new();
    public TestGenreRepository GenreRepository { get; } = new();
    public IMovieRepository Movies => MovieRepository;
    public IActorRepository Actors => ActorRepository;
    public IReviewRepository Reviews => ReviewRepository;
    public IGenreRepository Genres => GenreRepository;
    public int SaveCount { get; private set; }
    public Exception? SaveException { get; set; }

    public Task<IMovieReviewTransaction> BeginMovieReviewTransactionAsync(int movieId) =>
        Task.FromResult<IMovieReviewTransaction>(new TestTransaction());

    public Task<IDocumentaryTransaction> BeginDocumentaryTransactionAsync() =>
        Task.FromResult<IDocumentaryTransaction>(new TestTransaction());

    private sealed class TestTransaction : IMovieReviewTransaction, IDocumentaryTransaction
    {
        public Task CommitAsync() => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    public Task CompleteAsync()
    {
        SaveCount++;
        return SaveException is null ? Task.CompletedTask : Task.FromException(SaveException);
    }
}

internal sealed class TestMovieRepository : IMovieRepository
{
    public Movie? Single { get; set; }
    public Movie? Added { get; private set; }
    public Movie? Removed { get; private set; }
    public List<MovieActor> RemovedMovieActors { get; } = [];
    public MovieDetails? RemovedMovieDetails { get; private set; }
    public bool? Exists { get; set; }
    public bool? AssociationExistsAfterConflict { get; set; }
    public List<Movie> Items { get; set; } = [];
    public PagedResult<Movie> Page { get; set; } = new();
    public bool? TrackChanges { get; private set; }
    public int? RequestedId { get; private set; }
    public int? RequestedUpdateId { get; private set; }
    public MovieIncludeOptions? Include { get; private set; }
    public MovieFilter? Filter { get; private set; }
    public PagingParameters? Paging { get; private set; }

    public Task<IEnumerable<Movie>> GetAllFilteredAsync(
        MovieFilter filter,
        MovieIncludeOptions include
    )
    {
        Filter = filter;
        Include = include;
        return Task.FromResult<IEnumerable<Movie>>(Items);
    }

    public Task<PagedResult<Movie>> GetAllFilteredPagedAsync(
        MovieFilter filter,
        MovieIncludeOptions include,
        PagingParameters paging
    )
    {
        Filter = filter;
        Include = include;
        Paging = paging;
        return Task.FromResult(Page);
    }

    public Task<Movie?> GetSingleAsync(int id, MovieIncludeOptions include, bool trackChanges)
    {
        RequestedId = id;
        Include = include;
        TrackChanges = trackChanges;
        if (!trackChanges && include.ShowActors && AssociationExistsAfterConflict == false)
        {
            return Task.FromResult<Movie?>(new Movie { Id = id });
        }
        return Task.FromResult(Single);
    }

    public void Add(Movie movie) => Added = movie;

    public void Remove(Movie movie) => Removed = movie;

    public Task<Movie?> GetSingleForUpdateAsync(int id)
    {
        RequestedUpdateId = id;
        return Task.FromResult(Single);
    }

    public Task<bool> AnyAsync(int id) =>
        Exists.HasValue ? Task.FromResult(Exists.Value) : throw new NotSupportedException();

    public Task<bool> AnyWithTitleAsync(string title, int? excludeMovieId = null) =>
        Task.FromResult(
            Items.Any(movie =>
                movie.Id != excludeMovieId
                && string.Equals(
                    movie.Title.Trim(' '),
                    title.Trim(' '),
                    StringComparison.OrdinalIgnoreCase
                )
            )
        );

    public void Update(Movie movie) => throw new NotSupportedException();

    public void RemoveMovieActors(IEnumerable<MovieActor> movieActors) =>
        RemovedMovieActors.AddRange(movieActors);

    public void RemoveDetails(MovieDetails details) => RemovedMovieDetails = details;
}

internal sealed class TestActorRepository : IActorRepository
{
    public Actor? Single { get; set; }
    public Actor? Added { get; private set; }
    public Actor? Removed { get; private set; }
    public bool? Exists { get; set; }
    public List<Actor> Items { get; set; } = [];
    public PagedResult<Actor> Page { get; set; } = new();
    public bool? TrackChanges { get; private set; }
    public bool? IncludeMovies { get; private set; }
    public int? RequestedId { get; private set; }
    public PagingParameters? Paging { get; private set; }
    public int[]? RequestedIds { get; private set; }

    public Task<IEnumerable<Actor>> GetActorsForMovieAsync(int[] actorIds)
    {
        RequestedIds = actorIds;
        return Task.FromResult<IEnumerable<Actor>>(
            Items.Where(actor => actorIds.Contains(actor.Id)).ToList()
        );
    }

    public Task<Actor?> GetActorAsync(int actorId, bool trackChanges, bool includeMovies = false)
    {
        RequestedId = actorId;
        TrackChanges = trackChanges;
        IncludeMovies = includeMovies;
        return Task.FromResult(Single);
    }

    public Task<IEnumerable<Actor>> GetAllAsync(bool includeMovies)
    {
        IncludeMovies = includeMovies;
        return Task.FromResult<IEnumerable<Actor>>(Items);
    }

    public Task<PagedResult<Actor>> GetAllPagedAsync(bool includeMovies, PagingParameters paging)
    {
        IncludeMovies = includeMovies;
        Paging = paging;
        return Task.FromResult(Page);
    }

    public void Add(Actor actor) => Added = actor;

    public void Remove(Actor actor) => Removed = actor;

    public Task<bool> AnyAsync(int id) =>
        Exists.HasValue ? Task.FromResult(Exists.Value) : throw new NotSupportedException();
}

internal sealed class TestReviewRepository : IReviewRepository
{
    public Review? Single { get; set; }
    public Review? Added { get; private set; }
    public Review? Removed { get; private set; }
    public bool? Exists { get; set; }
    public List<Review> Items { get; set; } = [];
    public PagedResult<Review> Page { get; set; } = new();
    public bool? TrackChanges { get; private set; }
    public int? RequestedId { get; private set; }
    public PagingParameters? Paging { get; private set; }

    public Task<IEnumerable<Review>> GetAllAsync() => Task.FromResult<IEnumerable<Review>>(Items);

    public Task<IEnumerable<Review>> GetForMovieAsync(int movieId) =>
        Task.FromResult<IEnumerable<Review>>(
            Items.Where(review => review.MovieId == movieId).OrderBy(review => review.Id).ToList()
        );

    public Task<PagedResult<Review>> GetForMoviePagedAsync(int movieId, PagingParameters paging)
    {
        var items = Items
            .Where(review => review.MovieId == movieId)
            .OrderBy(review => review.Id)
            .ToList();
        var offset = ((long)paging.Page - 1) * paging.PageSize;
        return Task.FromResult(
            new PagedResult<Review>
            {
                Items =
                    offset >= items.Count
                        ? []
                        : items.Skip((int)offset).Take(paging.PageSize).ToList(),
                TotalItems = items.Count,
                CurrentPage = paging.Page,
                PageSize = paging.PageSize,
                TotalPages =
                    items.Count / paging.PageSize + (items.Count % paging.PageSize == 0 ? 0 : 1),
            }
        );
    }

    public Task<int> CountForMovieAsync(int movieId) =>
        Task.FromResult(Items.Count(review => review.MovieId == movieId));

    public Task<IReadOnlyList<int>> GetMovieIdsWithMoreThanAsync(int count) =>
        Task.FromResult<IReadOnlyList<int>>(
            Items
                .GroupBy(review => review.MovieId)
                .Where(group => group.Count() > count)
                .Select(group => group.Key)
                .ToList()
        );

    public Task<IReadOnlyList<Review>> GetExcessForMovieAsync(int movieId, int limit) =>
        Task.FromResult<IReadOnlyList<Review>>(
            Items
                .Where(review => review.MovieId == movieId)
                .OrderByDescending(review => review.Id)
                .Skip(limit)
                .ToList()
        );

    public Task<PagedResult<Review>> GetAllPagedAsync(PagingParameters paging)
    {
        Paging = paging;
        return Task.FromResult(Page);
    }

    public Task<Review?> GetAsync(int id, bool trackChanges)
    {
        RequestedId = id;
        TrackChanges = trackChanges;
        return Task.FromResult(Single);
    }

    public void Add(Review review) => Added = review;

    public void Remove(Review review) => Removed = review;

    public Task<bool> AnyAsync(int id) =>
        Exists.HasValue ? Task.FromResult(Exists.Value) : throw new NotSupportedException();

    public void Update(Review review) => throw new NotSupportedException();
}

internal sealed class TestGenreRepository : IGenreRepository
{
    public Genre? Single { get; set; }
    public Genre? Added { get; private set; }
    public Genre? Removed { get; private set; }
    public bool? ExistsAfterConflict { get; set; }
    public List<Genre> Items { get; set; } = [];
    public PagedResult<Genre> Page { get; set; } = new();
    public bool? TrackChanges { get; private set; }
    public int? RequestedId { get; private set; }
    public int[]? RequestedIds { get; private set; }
    public PagingParameters? Paging { get; private set; }

    public Task<IEnumerable<Genre>> GetAllGenresAsync() =>
        Task.FromResult<IEnumerable<Genre>>(Items);

    public Task<PagedResult<Genre>> GetAllGenresPagedAsync(PagingParameters paging)
    {
        Paging = paging;
        return Task.FromResult(Page);
    }

    public Task<Genre?> GetSingleGenreAsync(int id, bool trackChanges)
    {
        RequestedId = id;
        TrackChanges = trackChanges;
        return Task.FromResult(!trackChanges && ExistsAfterConflict == false ? null : Single);
    }

    public Task<IEnumerable<Genre>> GetGenresForMovieAsync(int[] genreIds)
    {
        RequestedIds = genreIds;
        return Task.FromResult<IEnumerable<Genre>>(
            Items.Where(genre => genreIds.Contains(genre.Id)).ToList()
        );
    }

    public void Remove(Genre genre) => Removed = genre;

    public Task<bool> HasMoviesExceedingDocumentaryLimitsAsync(int genreId) =>
        Task.FromResult(
            Single?.Id == genreId
                && Single.Movies.Any(movie =>
                    movie.MovieActors.Count > DocumentaryRules.MaximumActors
                    || movie.Details?.BudgetMax > DocumentaryRules.MaximumBudget
                )
        );

    public Task<bool> AnyWithNameAsync(string genreName, int? excludeGenreId = null) =>
        Task.FromResult(
            Items.Any(genre =>
                string.Equals(genre.GenreName, genreName, StringComparison.OrdinalIgnoreCase)
                && genre.Id != excludeGenreId
            )
        );

    public void Add(Genre genre) => Added = genre;
}
