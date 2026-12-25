import { ThemeProvider } from "@mui/material";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
  act,
  cleanup,
  fireEvent,
  render,
  screen,
  waitFor,
} from "@testing-library/react";
import axios, {
  AxiosError,
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from "axios";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import AppRoutes from "./routes";
import { ApiProvider } from "./shared/contexts/ApiProvider";
import { AuthProvider } from "./shared/contexts/AuthProvider";
import { NotificationProvider } from "./shared/contexts/notification/NotificationProvider";
import { UserProfileProvider } from "./shared/contexts/UserProfileContext";
import { UserSettingsProvider } from "./shared/contexts/UserSettingsContext";
import * as MobileUtils from "./shared/utils/MobileUtils";
import { theme } from "./styles/Theme";

// the book reader needs this on import, jsdom does not support it
vi.hoisted(() => {
  URL.createObjectURL = (): string => "blob:";
});

const PASSWORD = "a long test passphrase";
const SETUP_CODE = "test-setup-code-for-the-deployment-12345";
const PROFILE_KEY = "kapitelshelf.current.user.profile";
const PROFILES = [
  { id: "1", username: "Alice" },
  { id: "2", username: "Bob" },
];

// a small api, replies with [status, body]
let role: string | null;
let session: boolean;
let setupRequired: boolean;
let offline: boolean;
let providerLogoutUrl: string | null;
let accountProvider: string | null;
let requests: InternalAxiosRequestConfig[];

const reply = (config: InternalAxiosRequestConfig): [number, unknown] => {
  const body = config.data ? JSON.parse(config.data as string) : undefined;
  const url = new URL(config.url ?? "", "http://localhost");
  switch (`${config.method?.toUpperCase()} ${url.pathname}`) {
    case "GET /setup":
      return [200, setupRequired];
    case "POST /setup":
      if (body.code !== SETUP_CODE) {
        return [403, [{ description: "The setup code is invalid." }]];
      }
      setupRequired = false;
      return [204, undefined];
    case "GET /auth/me":
      return session
        ? [200, { id: "a", username: "admin", role, provider: accountProvider }]
        : [401, ""];
    case "GET /auth/providers":
      return [200, [{ name: "keycloak", displayName: "Keycloak" }]];
    case "POST /auth/login":
      if (body.password !== PASSWORD) {
        return [401, [{ description: "The username or password is invalid." }]];
      }
      session = true;
      return [204, undefined];
    case "POST /auth/logout":
      session = false;
      return [200, { redirectUrl: providerLogoutUrl }];
    case "GET /users":
      return [200, PROFILES];
    case "GET /users/1":
      return [200, PROFILES[0]];
    case "GET /users/2":
      return [200, PROFILES[1]];
    case "GET /tasks":
      return [
        200,
        [
          {
            name: "Update Watchlists",
            category: "Watchlist",
            state: 2,
            finishedReason: 0,
            lastExecution: "2026-01-01T12:00:00Z",
          },
        ],
      ];
    case "GET /cloudstorage/isconfigured":
      return [200, true];
    case "GET /accounts":
      return session ? [200, []] : [401, ""];
    default:
      return [200, []];
  }
};

const adapter = async (
  config: InternalAxiosRequestConfig
): Promise<AxiosResponse> => {
  requests.push(config);
  if (offline) {
    throw new AxiosError("Network Error", "ERR_NETWORK", config);
  }

  const [status, data] = reply(config);
  const response = { status, data, config, statusText: "", headers: {} };
  if (status >= 400) {
    throw new AxiosError("failed", undefined, config, undefined, response);
  }
  return response;
};

// never restored, so late requests cannot reach a real api
axios.defaults.adapter = adapter;

const renderApp = (path = "/"): void => {
  render(
    <QueryClientProvider
      client={
        new QueryClient({ defaultOptions: { queries: { retry: false } } })
      }
    >
      <ThemeProvider theme={theme} noSsr>
        <ApiProvider>
          <AuthProvider>
            <UserProfileProvider>
              <UserSettingsProvider>
                <NotificationProvider>
                  <MemoryRouter initialEntries={[path]}>
                    <AppRoutes />
                  </MemoryRouter>
                </NotificationProvider>
              </UserSettingsProvider>
            </UserProfileProvider>
          </AuthProvider>
        </ApiProvider>
      </ThemeProvider>
    </QueryClientProvider>
  );
};

const fill = (label: string, value: string): void => {
  fireEvent.change(screen.getByLabelText(label), { target: { value } });
};

const submitLogin = async (password = PASSWORD): Promise<void> => {
  await screen.findByLabelText("Password");
  fill("Username", "admin");
  fill("Password", password);
  fireEvent.click(screen.getByRole("button", { name: "Log in" }));
};

beforeEach(() => {
  role = "Admin";
  session = false;
  setupRequired = false;
  offline = false;
  providerLogoutUrl = null;
  accountProvider = null;
  requests = [];
  localStorage.clear();

  // use the desktop layout, jsdom has no layout
  window.matchMedia = vi.fn().mockImplementation((query: string) => ({
    matches: false,
    media: query,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    addListener: vi.fn(),
    removeListener: vi.fn(),
  }));
});

afterEach(cleanup);

describe("login", () => {
  it("is required before profiles are loaded, and sends cookies", async () => {
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp("/library");

    await screen.findByRole("button", { name: "Log in" });
    expect(screen.queryByText("Alice")).toBeNull();
    expect(requests.some((x) => x.url?.includes("/users"))).toBe(false);
    expect(requests.every((x) => x.withCredentials === true)).toBe(true);
    expect(screen.queryByText(/session has expired/)).toBeNull();
  });

  it("shows the profile selection afterwards", async () => {
    renderApp();
    await submitLogin();

    await screen.findByText("Alice");
    await screen.findByText("Bob");
  });

  it("returns to the page that required it", async () => {
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp("/settings/tasks");
    await submitLogin();

    await screen.findByText("Scheduled Tasks");
  });

  it("shows why it was rejected", async () => {
    renderApp();
    await submitLogin("wrong");

    await screen.findByText("The username or password is invalid.");
  });

  it("explains when the api cannot be reached", async () => {
    renderApp();
    await screen.findByLabelText("Password");
    offline = true;
    await submitLogin();

    await screen.findByText(/could not be reached/);
  });

  it("offers external providers", async () => {
    renderApp();

    const link = await screen.findByRole("link", {
      name: "Log in with Keycloak",
    });
    expect(link.getAttribute("href")).toMatch(
      /\/auth\/providers\/keycloak\/login$/
    );
  });

  it.each([
    ["ApprovalPending", /waiting for approval/, "Warning"],
    ["DuplicateUserName", /already used by another account/, "Error"],
    ["Unknown", /The login failed/, "Error"],
  ])(
    "explains the external login error %s",
    async (code, message, severity) => {
      renderApp(`/login?error=${code}`);

      const alert = (await screen.findByText(message)).closest(
        ".MuiAlert-root"
      );
      expect(alert?.className).toContain(`color${severity}`);

      // replaced by the error of the next login
      await submitLogin("wrong");
      await screen.findByText("The username or password is invalid.");
      expect(screen.queryByText(message)).toBeNull();
    }
  );

  it("is not required in the mobile app", async () => {
    vi.spyOn(MobileUtils, "IsMobileApp").mockReturnValue(true);
    vi.spyOn(MobileUtils, "IsMobileApiBaseUrlConfigured").mockReturnValue(true);
    renderApp();

    await screen.findByText("Alice");
    expect(requests.some((x) => x.url?.includes("/auth"))).toBe(false);
    expect(requests.some((x) => x.withCredentials)).toBe(false);
  });
});

describe("setup", () => {
  it("creates the administrator and logs in", async () => {
    setupRequired = true;
    renderApp();
    await screen.findByLabelText("Setup code");

    // everything else needs the setup code first
    const isDisabled = (element: HTMLElement): boolean =>
      element.matches(":disabled");
    const others = [
      screen.getByLabelText("Username"),
      screen.getByLabelText("Password"),
      screen.getByLabelText("Repeat password"),
    ];
    const submit = screen.getByRole("button", { name: "Create administrator" });
    expect(others.every(isDisabled)).toBe(true);

    fill("Setup code", "x".repeat(32));
    expect(others.some(isDisabled)).toBe(false);
    expect(isDisabled(submit)).toBe(true);
    fill("Username", "admin");
    fill("Password", PASSWORD);
    fill("Repeat password", "something else");
    fireEvent.blur(screen.getByLabelText("Repeat password"));
    await screen.findByText("Passwords do not match");
    expect(isDisabled(submit)).toBe(true);

    // changing either password updates the error
    fill("Password", "something else");
    await waitFor(() =>
      expect(screen.queryByText("Passwords do not match")).toBeNull()
    );
    fill("Password", PASSWORD);
    await screen.findByText("Passwords do not match");

    fill("Repeat password", PASSWORD);
    await waitFor(() => expect(isDisabled(submit)).toBe(false));

    // the setup code has a fixed length range
    for (const length of [31, 257]) {
      fill("Setup code", "x".repeat(length));
      fireEvent.blur(screen.getByLabelText("Setup code"));
      await screen.findByText("Setup code must have 32 to 256 characters");
      screen.getByText(/A one-time code/);
      expect([...others, submit].every(isDisabled)).toBe(true);

      fill("Setup code", "x".repeat(32));
      await waitFor(() => expect(isDisabled(submit)).toBe(false));
    }

    // removing the setup code disables everything again
    fill("Setup code", " ");
    await screen.findByText("Setup code is required");
    expect([...others, submit].every(isDisabled)).toBe(true);
    fill("Setup code", "x".repeat(32));
    await waitFor(() => expect(isDisabled(submit)).toBe(false));
    fireEvent.click(submit);
    await screen.findByText("The setup code is invalid.");

    fill("Setup code", SETUP_CODE);
    fireEvent.click(submit);
    await screen.findByText("Alice");
  });

  it("is not available once completed", async () => {
    renderApp("/setup");

    await screen.findByRole("button", { name: "Log in" });
  });
});

describe("session", () => {
  it("is restored on reload, together with the profile", async () => {
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp();

    await screen.findByRole("link", { name: "Home" });
  });

  it("asks to log in again when it expires, and keeps the profile", async () => {
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp();
    await screen.findByRole("link", { name: "Home" });

    session = false;
    await act(async () => {
      await axios.get("/accounts").catch(() => undefined);
    });
    await screen.findByText(/session has expired/);

    await submitLogin();
    await screen.findByRole("link", { name: "Home" });
  });

  it("is cleared on logout, together with the profile", async () => {
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp();
    await screen.findByRole("link", { name: "Home" });

    fireEvent.click(screen.getByRole("img", { name: "Alice" }));
    fireEvent.click(await screen.findByRole("menuitem", { name: "Log out" }));

    await screen.findByRole("button", { name: "Log in" });
    expect(session).toBe(false);
    expect(screen.queryByText(/session has expired/)).toBeNull();
    await waitFor(() => expect(localStorage.getItem(PROFILE_KEY)).toBeNull());

    await submitLogin();
    await screen.findByText("Who's reading?");
  });
});

describe("account section", () => {
  it.each([
    ["Admin", null, "Administrator", "Username and password"],
    ["User", "keycloak", "User", "Keycloak"],
    ["User", "removed", "User", "removed"],
  ])(
    "shows role %s and login %s below the profile",
    async (accountRole, provider, roleText, loginText) => {
      role = accountRole;
      accountProvider = provider;
      session = true;
      localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
      renderApp("/profile");

      await screen.findByRole("heading", { name: "Account" });
      screen.getByText("admin");
      screen.getByText(roleText);
      await screen.findByText(loginText);

      fireEvent.click(screen.getByRole("button", { name: "Log out" }));
      await screen.findByRole("button", { name: "Log in" });
    }
  );
});

describe("external session", () => {
  it("is also ended at the provider on logout", async () => {
    session = true;
    // jsdom can only navigate within the page
    providerLogoutUrl = `${window.location.origin}/#provider-logout`;
    renderApp();

    fireEvent.click(await screen.findByRole("button", { name: /Log out/ }));

    await screen.findByRole("button", { name: "Log in" });
    await waitFor(() => expect(window.location.hash).toBe("#provider-logout"));
    window.location.hash = "";
  });
});

describe("permissions", () => {
  it.each(PROFILES)(
    "hide admin pages from regular users with profile $username",
    async (profile) => {
      role = "User";
      session = true;
      localStorage.setItem(PROFILE_KEY, JSON.stringify(profile));
      renderApp("/settings");

      // redirected to the home page, the settings open the first allowed page
      await screen.findByText(/Welcome to your personal library/);
      fireEvent.click(screen.getByRole("link", { name: "Settings" }));
      await screen.findByText("Scheduled Tasks");

      await screen.findByRole("link", { name: "Manage Library" });
      expect(screen.queryByRole("link", { name: "General" })).toBeNull();
      screen.getByRole("link", { name: "Tasks" });
      screen.getByRole("link", { name: "Cloud Storages" });
    }
  );

  it("let regular users configure cloud storages", async () => {
    role = "User";
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp("/settings/cloudstorages");

    await screen.findByLabelText("Configure OneDrive");
  });

  it("let regular users see the last watchlist update", async () => {
    role = "User";
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp("/watchlist");

    await screen.findByText(/Last updated/);
  });

  it("stay the same when the profile is switched", async () => {
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp();
    fireEvent.click(await screen.findByRole("link", { name: "Settings" }));
    await screen.findByRole("link", { name: "General" });

    fireEvent.click(screen.getByRole("img", { name: "Alice" }));
    fireEvent.click(
      await screen.findByRole("menuitem", { name: "Switch Profile" })
    );
    fireEvent.click(await screen.findByText("Bob"));

    fireEvent.click(await screen.findByRole("link", { name: "Settings" }));
    await screen.findByRole("link", { name: "General" });
    expect(session).toBe(true);
  });
});

describe("sidebar", () => {
  it("opens the first settings page and shows the others", async () => {
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    renderApp();

    const settings = await screen.findByRole("link", { name: "Settings" });
    expect(screen.queryByRole("link", { name: "General" })).toBeNull();

    fireEvent.click(settings);
    await screen.findByRole("heading", { name: "Settings" });
    screen.getByRole("link", { name: "General" });
    screen.getByRole("link", { name: "Tasks" });

    fireEvent.click(screen.getByRole("link", { name: "Home" }));
    await waitFor(() =>
      expect(screen.queryByRole("link", { name: "General" })).toBeNull()
    );
  });
});
