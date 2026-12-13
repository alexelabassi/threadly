import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft } from 'lucide-react';
import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { toast } from 'sonner';
import { ErrorState } from '../../../components/common/states';
import { Button } from '../../../components/ui/button';
import { useSession } from '../../auth/hooks';
import { useCommunity } from '../../communities/hooks';
import { moderationApi, reportsKey } from '../api';
import { CommentReportQueue } from '../components/comment-report-queue';
import { ManageModerators } from '../components/manage-moderators';
import { RemovePostDialog } from '../components/remove-post-dialog';

function ReportQueue({ communityId, viewerId }: { communityId: string; viewerId: string }) {
  const [page, setPage] = useState(1);
  const client = useQueryClient();
  const reports = useQuery({
    queryKey: [...reportsKey(communityId), viewerId, page],
    queryFn: () => moderationApi.reports(communityId, page),
    staleTime: 0,
    gcTime: 0,
    retry: false,
  });
  const dismissal = useMutation({
    mutationFn: (reportId: string) => moderationApi.dismiss(communityId, reportId),
    onSuccess: () => toast.success('Report dismissed.'),
    onSettled: () => client.invalidateQueries({ queryKey: reportsKey(communityId) }),
  });

  if (reports.isPending)
    return (
      <p className="state-card" role="status">
        Loading reports…
      </p>
    );
  if (reports.error)
    return <ErrorState message={reports.error.message} retry={() => void reports.refetch()} />;

  return (
    <section aria-labelledby="reports-heading">
      <h2 id="reports-heading" className="mb-4 text-lg font-semibold">
        Pending reports
      </h2>
      {dismissal.error && (
        <p className="form-error mb-4" role="alert">
          {dismissal.error.message}
        </p>
      )}
      {reports.data.items.length === 0 ? (
        <p className="state-card" role="status">
          {reports.data.totalCount > 0
            ? 'There are no reports on this page.'
            : 'No pending reports.'}
        </p>
      ) : (
        <ul className="feed-list">
          {reports.data.items.map((report) => (
            <li key={report.id} className="post-card [overflow-wrap:anywhere]">
              <h3 className="font-semibold">
                <Link to={`/posts/${report.postId}`} className="underline">
                  {report.postTitle}
                </Link>
              </h3>
              <p className="mt-1 text-xs text-[var(--muted)]">
                Post by {report.postAuthor.username} · Reported{' '}
                <time dateTime={report.createdAt}>
                  {new Date(report.createdAt).toLocaleDateString()}
                </time>
              </p>
              <h4 className="mt-4 text-sm font-semibold">Report reason</h4>
              <p className="mt-1 whitespace-pre-wrap text-sm">{report.reason}</p>
              <div className="mt-4 flex flex-wrap gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  disabled={dismissal.isPending}
                  onClick={() => dismissal.mutate(report.id)}
                >
                  Dismiss report
                </Button>
                <RemovePostDialog
                  communityId={communityId}
                  postId={report.postId}
                  title={report.postTitle}
                />
              </div>
            </li>
          ))}
        </ul>
      )}
      {(page > 1 || reports.data.totalPages > 1) && (
        <nav className="pagination" aria-label="Report pages">
          <Button
            variant="outline"
            size="sm"
            disabled={page === 1}
            onClick={() => setPage(Math.min(page - 1, Math.max(1, reports.data.totalPages)))}
          >
            Previous
          </Button>
          <span>Page {page}</span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= reports.data.totalPages}
            onClick={() => setPage(page + 1)}
          >
            Next
          </Button>
        </nav>
      )}
    </section>
  );
}

export function ModerationPage() {
  const { communityId } = useParams();
  const { data: user } = useSession();
  const community = useCommunity(communityId);
  const backTo = communityId ? `/communities/${communityId}` : '/communities';

  return (
    <>
      <Link to={backTo} className="back-link">
        <ArrowLeft size={16} /> Back to community
      </Link>
      {community.isPending ? (
        <p className="state-card" role="status">
          Loading moderation…
        </p>
      ) : community.error ? (
        <ErrorState message={community.error.message} retry={() => void community.refetch()} />
      ) : !community.data.canModerate || !user ? (
        <ErrorState message="Only this community’s moderators can view its reports." />
      ) : (
        <>
          <header className="page-heading">
            <h1>Moderation</h1>
            <p>{community.data.name}</p>
          </header>
          <ReportQueue communityId={community.data.id} viewerId={user.id} />
          <CommentReportQueue
            key={`${community.data.id}-${user.id}`}
            communityId={community.data.id}
            viewerId={user.id}
          />
          {community.data.owner.id === user.id && (
            <ManageModerators communityId={community.data.id} viewerId={user.id} />
          )}
        </>
      )}
    </>
  );
}
