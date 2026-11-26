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
  moderators: (communityId: string) => api<Author[]>(`${moderationPath(communityId)}/moderators`),
  setModerator: (communityId: string, username: string, enabled: boolean) =>
    api<void>(`${moderationPath(communityId)}/moderators/${encodeURIComponent(username)}`, {
      method: enabled ? 'PUT' : 'DELETE',
    }),
};
