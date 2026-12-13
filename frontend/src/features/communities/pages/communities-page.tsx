import { Plus, Search, Users } from 'lucide-react';
import { Link, useSearchParams } from 'react-router-dom';
import { ErrorState } from '../../../components/common/states';
import { Button } from '../../../components/ui/button';
import { useCommunities } from '../hooks';

export function CommunitiesPage() {
  const [params, setParams] = useSearchParams();
  const search = params.get('q')?.trim() ?? '';
  const communities = useCommunities(search);

  return (
    <>
      <header className="page-heading flex flex-wrap items-center justify-between gap-4">
        <h1>Communities</h1>
        <Button asChild>
          <Link to="/communities/new">
            <Plus size={16} /> Create community
          </Link>
        </Button>
      </header>

      <form
        className="field"
        role="search"
        aria-label="Communities"
        onSubmit={(event) => {
          event.preventDefault();
          const query = String(new FormData(event.currentTarget).get('q') ?? '').trim();
          setParams(query ? { q: query } : {});
        }}
      >
        <label htmlFor="community-search">Search by name</label>
        <div className="flex flex-wrap items-center gap-2">
          <input
            key={search}
            className="min-w-0 flex-1"
            id="community-search"
            name="q"
            type="search"
            defaultValue={search}
          />
          <Button type="submit">
            <Search size={16} /> Search
          </Button>
          {search && (
            <Button variant="outline" asChild>
              <Link to="/communities">Clear</Link>
            </Button>
          )}
        </div>
      </form>

      <div aria-live="polite">
        {communities.isPending ? (
          <p className="state-card" role="status">
            Loading communities…
          </p>
        ) : communities.error ? (
          <ErrorState
            message={communities.error.message}
            retry={() => void communities.refetch()}
          />
        ) : communities.data.length === 0 ? (
          <p className="state-card">
            {search ? `No communities match “${search}”.` : 'There are no public communities yet.'}
          </p>
        ) : (
          <ul className="feed-list">
            {communities.data.map((community) => (
              <li key={community.id}>
                <Link
                  className="post-card block [overflow-wrap:anywhere]"
                  to={`/communities/${community.id}`}
                >
                  <h2 className="text-lg font-semibold">{community.name}</h2>
                  <p className="mt-2 text-sm text-[var(--muted)]">{community.description}</p>
                  <div className="mt-4 flex flex-wrap items-center gap-3 text-xs text-[var(--muted)]">
                    <span className="inline-flex items-center gap-1.5">
                      <Users size={14} aria-hidden="true" />
                      {community.memberCount} {community.memberCount === 1 ? 'member' : 'members'}
                    </span>
                    {community.isMember && (
                      <span className="font-medium text-[var(--accent)]">Joined</span>
                    )}
                  </div>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </div>
    </>
  );
}
