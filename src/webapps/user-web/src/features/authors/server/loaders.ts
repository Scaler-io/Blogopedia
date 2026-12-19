import 'server-only';
import type { AuthorSummary } from '@/features/authors/types';
import { MOCK_AUTHORS } from '@/mocks/blog-fixtures';

export async function getAllAuthors(): Promise<AuthorSummary[]> {
  return [...MOCK_AUTHORS];
}

export async function getAuthorById(userId: string): Promise<AuthorSummary | null> {
  return MOCK_AUTHORS.find((author) => author.userId === userId) ?? null;
}

export async function getAuthorsMap(): Promise<ReadonlyMap<string, AuthorSummary>> {
  return new Map(MOCK_AUTHORS.map((author) => [author.userId, author]));
}
