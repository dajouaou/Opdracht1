export async function csrfFetch(url, options = {}) {
  const method = (options.method ?? "GET").toUpperCase();
  if (method === "GET") return fetch(url, options);

  const response = await fetch("/api/auth/csrf", { credentials: "include" });
  if (!response.ok) throw new Error("CSRF-token ophalen mislukt");
  const { token } = await response.json();

  const headers = new Headers(options.headers);
  headers.set("X-XSRF-TOKEN", token);
  return fetch(url, { ...options, headers });
}