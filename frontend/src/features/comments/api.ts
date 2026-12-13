import { api } from '../../api/client';
import type { PageResult } from '../posts/types';
import type { Comment, CommentValues } from './types';

const path = (postId: string) => `/posts/${encodeURIComponent(postId)}/comments`;

export const commentsApi = {
  list: (postId: string, page: number) =>
    api<PageResult<Comment>>(`${path(postId)}?page=${page}&pageSize=10`),
  create: (postId: string, values: CommentValues) =>
    api<Comment>(path(postId), { method: 'POST', body: JSON.stringify(values) }),
  update: (postId: string, id: string, values: CommentValues) =>
    api<Comment>(`${path(postId)}/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(values),
    }),
  delete: (postId: string, id: string) =>
    api<void>(`${path(postId)}/${encodeURIComponent(id)}`, { method: 'DELETE' }),
};
