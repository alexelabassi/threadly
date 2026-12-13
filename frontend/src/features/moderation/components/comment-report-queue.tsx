import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { toast } from 'sonner';
import { ErrorState } from '../../../components/common/states';
import { Button } from '../../../components/ui/button';
import { commentReportsKey, moderationApi } from '../api';
import { RemoveCommentDialog } from './remove-comment-dialog';

export function CommentReportQueue({
  communityId,
  viewerId,
}: {
  communityId: string;
  viewerId: string;
}) {
  const [page, setPage] = useState(1);
  const client = useQueryClient();
  const reports = useQuery({
    queryKey: [...commentReportsKey(communityId), viewerId, page],
    queryFn: () => moderationApi.commentReports(communityId, page),
    staleTime: 0,
    gcTime: 0,
    retry: false,
  });
  const dismissal = useMutation({
    mutationFn: (reportId: string) => moderationApi.dismissCommentReport(communityId, reportId),
    onSuccess: () => toast.success('Report dismissed.'),
    onSettled: () => client.invalidateQueries({ queryKey: commentReportsKey(communityId) }),
  });

  if (reports.isPending)
    return (
      <p className="state-card" role="status">
        Loading comment reports…
      </p>
    );
  if (reports.error)
    return <ErrorState message={reports.error.message} retry={() => void reports.refetch()} />;

  return (
    <section aria-labelledby="comment-reports-heading">
      <h2 id="comment-reports-heading" className="mb-4 mt-8 text-lg font-semibold">
        Pending comment reports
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
            : 'No pending comment reports.'}
        </p>
      ) : (
        <ul className="feed-list">
          {reports.data.items.map((report) => (
            <li key={report.id} className="post-card [overflow-wrap:anywhere]">
              <h3 className="font-semibold">
                <Link to={`/posts/${report.postId}#comments`} className="underline">
                  {report.postTitle}
                </Link>
              </h3>
              <p className="mt-1 text-xs text-[var(--muted)]">
                Comment by {report.commentAuthor.username} · Reported{' '}
                <time dateTime={report.createdAt}>
                  {new Date(report.createdAt).toLocaleDateString()}
                </time>
              </p>
              <h4 className="mt-4 text-sm font-semibold">Reported comment</h4>
              <p className="mt-1 whitespace-pre-wrap text-sm">{report.content}</p>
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
                <RemoveCommentDialog communityId={communityId} report={report} />
              </div>
            </li>
          ))}
        </ul>
      )}
      {(page > 1 || reports.data.totalPages > 1) && (
        <nav className="pagination" aria-label="Comment report pages">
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
