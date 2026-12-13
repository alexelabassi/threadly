import type { Author } from '../posts/types';

export interface Comment {
  id: string;
  postId: string;
  content: string;
  author: Author;
  createdAt: string;
  updatedAt: string | null;
}

export interface CommentValues {
  content: string;
}
