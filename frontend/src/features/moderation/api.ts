import { api } from '../../api/client';
import type { Author, PageResult } from '../posts/types';

export interface PostReport {
  id: string;
  postId: string;
  postTitle: string;
  postAuthor: Author;
  reason: string;
  createdAt: string;
}

export interface CommentReport {
  id: string;
  commentId: string;
  postId: string;
  postTitle: string;
  content: string;
  commentAuthor: Author;
  reason: string;
  createdAt: string;
}

export const commentReportsKey = (communityId: string) =>
  ['moderation', 'comment-reports', communityId] as const;

const moderationPath = (communityId: string) =>
  `/communities/${encodeURIComponent(communityId)}/moderation`;

export const reportsKey = (communityId: string) => ['moderation', 'reports', communityId] as const;

export const moderationApi = {
  report: (postId: string, reason: string) =>
    api<void>(`/posts/${postId}/reports`, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),
  reports: (communityId: string, page: number) =>
    api<PageResult<PostReport>>(`${moderationPath(communityId)}/reports?page=${page}`),
  dismiss: (communityId: string, reportId: string) =>
    api<void>(`${moderationPath(communityId)}/reports/${reportId}/dismiss`, { method: 'POST' }),
  removePost: (communityId: string, postId: string) =>
    api<void>(`${moderationPath(communityId)}/posts/${postId}`, { method: 'DELETE' }),
  reportComment: (postId: string, commentId: string, reason: string) =>
    api<void>(`/posts/${postId}/comments/${commentId}/reports`, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),
  commentReports: (communityId: string, page: number) =>
    api<PageResult<CommentReport>>(`${moderationPath(communityId)}/comment-reports?page=${page}`),
  dismissCommentReport: (communityId: string, reportId: string) =>
    api<void>(`${moderationPath(communityId)}/comment-reports/${reportId}/dismiss`, {
      method: 'POST',
    }),
  removeComment: (communityId: string, commentId: string) =>
    api<void>(`${moderationPath(communityId)}/comments/${commentId}`, { method: 'DELETE' }),
  moderators: (communityId: string) => api<Author[]>(`${moderationPath(communityId)}/moderators`),
  setModerator: (communityId: string, username: string, enabled: boolean) =>
    api<void>(`${moderationPath(communityId)}/moderators/${encodeURIComponent(username)}`, {
      method: enabled ? 'PUT' : 'DELETE',
    }),
};
