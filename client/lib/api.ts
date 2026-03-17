// SSR（Next.js コンテナ内）は Docker 内部 URL、ブラウザは公開 URL を使う
const API_BASE =
  typeof window === "undefined"
    ? (process.env.API_URL          ?? "http://api:8080")   // server-side
    : (process.env.NEXT_PUBLIC_API_URL ?? "http://127.0.0.1/api"); // client-side

// ─── 型定義 ──────────────────────────────────────────────────

export interface Diary {
  id: string;
  title: string;
  body: string;
  imageUrl: string;
  createdAt: string;
}

export interface DiaryList {
  items: Diary[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ApiError {
  message: string;
  code: string;
  details?: Record<string, string[]>;
}

// ─── ヘルパー ─────────────────────────────────────────────────

async function handleResponse<T>(res: Response): Promise<T> {
  if (!res.ok) {
    let err: ApiError = { message: "API エラーが発生しました", code: "UNKNOWN" };
    try {
      err = await res.json();
    } catch {}
    throw err;
  }
  if (res.status === 204) return undefined as unknown as T;
  return res.json() as Promise<T>;
}

// ─── API 関数 ─────────────────────────────────────────────────

export async function fetchDiaries(page = 1, pageSize = 10): Promise<DiaryList> {
  const res = await fetch(
    `${API_BASE}/diaries?page=${page}&pageSize=${pageSize}`,
    { cache: "no-store" }
  );
  return handleResponse<DiaryList>(res);
}

export async function fetchDiary(id: string): Promise<Diary> {
  const res = await fetch(`${API_BASE}/diaries/${id}`, { cache: "no-store" });
  return handleResponse<Diary>(res);
}

export async function createDiary(data: FormData): Promise<Diary> {
  const res = await fetch(`${API_BASE}/diaries`, {
    method: "POST",
    body: data,
  });
  return handleResponse<Diary>(res);
}

export async function updateDiary(id: string, data: FormData): Promise<Diary> {
  const res = await fetch(`${API_BASE}/diaries/${id}`, {
    method: "PUT",
    body: data,
  });
  return handleResponse<Diary>(res);
}

export async function deleteDiary(id: string): Promise<void> {
  const res = await fetch(`${API_BASE}/diaries/${id}`, { method: "DELETE" });
  return handleResponse<void>(res);
}

// ─── ユーティリティ ──────────────────────────────────────────

export function formatDate(iso: string): string {
  return new Date(iso).toLocaleDateString("ja-JP", {
    year: "numeric",
    month: "long",
    day: "numeric",
  });
}

export function excerpt(text: string, len = 80): string {
  return text.length <= len ? text : text.slice(0, len) + "…";
}
