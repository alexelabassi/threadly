import { formatDistanceToNowStrict } from 'date-fns';
import { ArrowUpRight, Clock3, MessageSquare } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Avatar } from '../../../components/ui/avatar';
import { readingTime } from '../../../lib/utils';
import type { Post } from '../types';

export function PostCard({ post, showCommunity }: { post: Post; showCommunity: boolean }) {
  return (
    <article className="post-card">
      <div className="post-meta">
        <Link to={`/u/${post.author.username}`} className="author-link">
          <Avatar username={post.author.username} />
          <span>{post.author.username}</span>
        </Link>
        <span className="meta-dot">·</span>
        <time dateTime={post.createdAt} title={new Date(post.createdAt).toLocaleString()}>
          {formatDistanceToNowStrict(new Date(post.createdAt), { addSuffix: true })}
        </time>
      </div>
      {showCommunity && post.community && (
        <p className="mt-2 text-xs [overflow-wrap:anywhere]">
          Posted in{' '}
          <Link className="font-semibold underline" to={`/communities/${post.community.id}`}>
            {post.community.name}
          </Link>
        </p>
      )}
      <Link to={`/posts/${post.id}`} className="post-content-link">
        <h2>{post.title}</h2>
        <p className="post-excerpt">{post.content}</p>
      </Link>
      <div className="post-footer">
        <span>
          <Clock3 size={13} />
          {readingTime(post.content)} min read
          {post.updatedAt && <span className="edited-tag"> · Edited</span>}
        </span>
        <Link to={`/posts/${post.id}#comments`} className="comment-count">
          <MessageSquare size={14} />
          {post.commentCount} {post.commentCount === 1 ? 'comment' : 'comments'}
        </Link>
        <Link to={`/posts/${post.id}`} className="read-post">
          Read post
          <ArrowUpRight size={15} />
        </Link>
      </div>
    </article>
  );
}
