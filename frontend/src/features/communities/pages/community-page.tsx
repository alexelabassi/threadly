import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Plus, Shield, Users } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { ApiError } from '../../../api/client';
import { ErrorState } from '../../../components/common/states';
import { Button } from '../../../components/ui/button';
import { sessionKey, useSession } from '../../auth/hooks';
import { PostList } from '../../posts/components/post-list';
import { communitiesApi } from '../api';
import { communityDetailKey, communityListKey, useCommunity } from '../hooks';

export function CommunityPage() {
  const { communityId } = useParams();
  const session = useSession();
  const user = session.data;
  const query = useCommunity(communityId);
  const client = useQueryClient();
  const membership = useMutation({
    mutationFn: ({ id, join }: { id: string; join: boolean }) =>
      communitiesApi.membership(id, join),
    onSuccess: (updated) => {
      client.setQueryData([...communityDetailKey(updated.id), user?.id], updated);
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 401)
        void client.invalidateQueries({ queryKey: sessionKey });
    },
    onSettled: () =>
      Promise.all([
        client.invalidateQueries({ queryKey: communityListKey }),
        client.invalidateQueries({ queryKey: communityDetailKey(communityId) }),
        client.invalidateQueries({ queryKey: ['posts', 'list'] }),
      ]),
  });

  return (
    <>
      <Link className="back-link" to="/communities">
        <ArrowLeft size={16} /> Back to communities
      </Link>
      {query.isPending ? (
        <p className="state-card" role="status">
          Loading community…
        </p>
      ) : query.error ? (
        <ErrorState
          message={query.error.message}
          retry={
            query.error instanceof ApiError && query.error.status === 404
              ? undefined
              : () => void query.refetch()
          }
        />
      ) : (
        <>
          <section className="post-card mb-6 [overflow-wrap:anywhere]">
            <div className="page-heading mb-4">
              <h1>{query.data.name}</h1>
            </div>
            <p className="whitespace-pre-wrap text-sm">{query.data.description}</p>
            <p className="mt-4 text-sm text-[var(--muted)]">
              Owned by{' '}
              <Link className="underline" to={`/u/${query.data.owner.username}`}>
                {query.data.owner.username}
              </Link>
            </p>
            <div className="mt-5 flex flex-wrap items-center gap-3">
              <span className="flex items-center gap-2 text-sm" aria-live="polite">
                <Users size={17} aria-hidden="true" />
                {query.data.memberCount} {query.data.memberCount === 1 ? 'member' : 'members'}
              </span>
              {user ? (
                <>
                  <Button
                    variant={query.data.isMember ? 'outline' : 'default'}
                    disabled={membership.isPending}
                    onClick={() =>
                      membership.mutate({ id: query.data.id, join: !query.data.isMember })
                    }
                  >
                    {query.data.isMember ? 'Leave' : 'Join'}
                  </Button>
                  {query.data.canModerate && (
                    <Button variant="outline" asChild>
                      <Link to={`/communities/${query.data.id}/moderation`}>
                        <Shield size={16} /> Moderation
                      </Link>
                    </Button>
                  )}
                  {query.data.isMember && (
                    <Button variant="outline" asChild>
                      <Link to={`/communities/${query.data.id}/posts/new`}>
                        <Plus size={16} /> Create post
                      </Link>
                    </Button>
                  )}
                </>
              ) : (
                !session.isPending && (
                  <Button variant="outline" asChild>
                    <Link
                      to={`/login?returnTo=${encodeURIComponent(`/communities/${query.data.id}`)}`}
                    >
                      Log in to join
                    </Link>
                  </Button>
                )
              )}
            </div>
            {membership.error && (
              <p className="form-error mt-4" role="alert">
                {membership.error.message}
              </p>
            )}
          </section>
          <h2 className="mb-4 text-xl font-semibold">Posts</h2>
          <PostList communityId={query.data.id} />
        </>
      )}
    </>
  );
}
