import { OpenExternalPage } from "../../../shared/utils/MobileUtils";

const VERIFIER_KEY = "kapitelshelf.mobile.login-verifier";

const ToHex = (bytes: Uint8Array): string =>
  Array.from(bytes, (x) => x.toString(16).padStart(2, "0")).join("");

/**
 * Start an external login in the browser. Many providers do not allow a login inside of an app.
 * Only this app knows the verifier, so no other app can use the returned code.
 */
export const StartAppLogin = async (loginUrl: string): Promise<void> => {
  const verifier = ToHex(crypto.getRandomValues(new Uint8Array(32)));
  const challenge = await crypto.subtle.digest(
    "SHA-256",
    new TextEncoder().encode(verifier)
  );

  // android can close the app while the browser is open
  localStorage.setItem(VERIFIER_KEY, verifier);
  await OpenExternalPage(
    `${loginUrl}?appChallenge=${ToHex(new Uint8Array(challenge))}`
  );
};

/**
 * Get the verifier of the started login, it can only be used once.
 */
export const TakeAppLoginVerifier = (): string | null => {
  const verifier = localStorage.getItem(VERIFIER_KEY);
  localStorage.removeItem(VERIFIER_KEY);
  return verifier;
};
