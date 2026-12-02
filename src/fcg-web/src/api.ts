const apiUrl = import.meta.env.VITE_API_URL ?? "http://localhost:5000";

export type User = {
  id: string;
  name: string;
  email: string;
  role: "User" | "Admin";
  isActive: boolean;
  createdAt: string;
};

export type Game = {
  id: string;
  title: string;
  description: string;
  price: number;
  discountPercent: number | null;
};

export type Promotion = {
  id: string;
  name: string;
  description: string;
  discountPercent: number;
  startsAt: string;
  endsAt: string;
  gameId: string | null;
  gameTitle: string | null;
};

export type OwnedGame = Omit<Game, "discountPercent"> & { acquiredAt: string };

export type AuthResult = { token: string; expiresAt: string; user: User };

export async function api<T>(
  path: string,
  options: RequestInit = {},
  token?: string,
): Promise<T> {
  const headers = new Headers(options.headers);
  if (options.body && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }
  if (token) headers.set("Authorization", `Bearer ${token}`);

  const response = await fetch(`${apiUrl}${path}`, { ...options, headers });
  if (!response.ok) {
    const body = await response.json().catch(() => null) as
      | { detail?: string; title?: string; message?: string; errors?: Record<string, string[]> }
      | null;
    const validation = body?.errors
      ? Object.values(body.errors).flat().join(" ")
      : undefined;
    throw new Error(validation ?? body?.detail ?? body?.message ?? body?.title ?? `Erro ${response.status}`);
  }
  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}
