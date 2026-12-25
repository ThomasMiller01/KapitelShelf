import { createHash } from "node:crypto";

import { Capacitor } from "@capacitor/core";
import { ThemeProvider } from "@mui/material";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
  act,
  cleanup,
  fireEvent,
  render,
  screen,
  waitFor,
  within,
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
import { UrlToFile } from "./shared/utils/FileUtils";
import { theme } from "./styles/Theme";

// the book reader needs this on import, jsdom does not support it
vi.hoisted(() => {
  URL.createObjectURL = (): string => "blob:";
  URL.revokeObjectURL = (): void => undefined;
});

// the native parts of the mobile app
const native = vi.hoisted(() => ({
  open: vi.fn(),
  clearAllCookies: vi.fn(),
  downloadFile: vi.fn(),
  launchUrl: undefined as string | undefined,
  onUrlOpen: undefined as ((event: { url: string }) => void) | undefined,
}));
vi.mock("@capacitor/app", () => ({
  App: {
    addListener: async (
      _: string,
      handler: (event: { url: string }) => void
    ) => {
      native.onUrlOpen = handler;
      return { remove: vi.fn() };
    },
    getLaunchUrl: async () =>
      native.launchUrl ? { url: native.launchUrl } : undefined,
  },
}));
vi.mock("@capacitor/browser", () => ({ Browser: { open: native.open } }));
vi.mock("@capacitor/core", async (importOriginal) => ({
  ...(await importOriginal<typeof import("@capacitor/core")>()),
  CapacitorCookies: { clearAllCookies: native.clearAllCookies },
}));
vi.mock("@capacitor/file-transfer", () => ({
  FileTransfer: { downloadFile: native.downloadFile },
}));
vi.mock("@capacitor/filesystem", () => ({
  Directory: { Documents: "DOCUMENTS" },
  Filesystem: {
    getUri: async ({ path }: { path: string }) => ({
      uri: `file:///Documents/${path}`,
    }),
  },
}));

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
let accounts: Record<string, unknown>[];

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
    case "POST /auth/app-login":
      if (body.code !== "valid") {
        return [401, [{ code: body.code, description: "failed" }]];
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
    case "GET /books/1":
      return [
        200,
        {
          id: "1",
          title: "Book",
          location: { type: 1, fileInfo: { fileName: "a/b.epub" } },
        },
      ];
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
      return session ? [200, accounts] : [401, ""];
    case "POST /accounts":
      if (accounts.some((x) => x.username === body.username)) {
        return [400, [{ description: "Username is already taken." }]];
      }
      accounts = [...accounts, { id: "d", isDisabled: false, ...body }];
      return [204, undefined];
    case "PUT /accounts/b/disabled":
      accounts = accounts.map((x) =>
        x.id === "b" ? { ...x, isDisabled: body.disabled } : x
      );
      return [204, undefined];
    case "DELETE /accounts/b":
      accounts = accounts.filter((x) => x.id !== "b");
      return [204, undefined];
    case "PUT /auth/password":
      return body.currentPassword === PASSWORD
        ? [204, undefined]
        : [400, [{ description: "The current password is wrong." }]];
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
  accounts = [
    { id: "a", username: "admin", role: "Admin", isDisabled: false },
    { id: "b", username: "reader", role: "User", isDisabled: false },
    { id: "c", username: "guest", provider: "keycloak", isDisabled: false },
  ];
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
    ["AccountDisabled", /account is disabled/, "Error"],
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
    ["Admin", null, "Administrator", "KapitelShelf"],
    ["User", "keycloak", "User", "keycloak"],
    ["User", "removed", "User", "removed"],
  ])(
    "shows role %s and provider %s below the profile",
    async (accountRole, provider, roleText, providerText) => {
      role = accountRole;
      accountProvider = provider;
      session = true;
      localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
      renderApp("/profile");

      await screen.findByRole("heading", { name: "Account" });
      screen.getByText("admin");
      screen.getByText(roleText);
      // the app name is also shown in the sidebar
      const property = screen.getByText("Provider").parentElement;
      expect(property?.textContent).toContain(providerText);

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

describe("account management", () => {
  const click = (name: string | RegExp): void => {
    fireEvent.click(screen.getByRole("button", { name }));
  };
  const clickMore = async (account: string, name: string): Promise<void> => {
    // the page is not accessible until the previous dialog or menu is closed
    fireEvent.click(
      await screen.findByRole("button", { name: `More actions for ${account}` })
    );
    fireEvent.click(await screen.findByRole("menuitem", { name }));
    await waitFor(() => expect(screen.queryByRole("menu")).toBeNull());
  };
  const accountRequests = (method: string): InternalAxiosRequestConfig[] =>
    requests.filter(
      (x) => x.method === method && /\/(accounts|auth)/.test(x.url ?? "")
    );
  const lastRequest = (method: string): [string, unknown] => {
    const request = accountRequests(method).pop();
    return [
      new URL(request?.url ?? "", "http://localhost").pathname,
      request?.data && JSON.parse(request.data as string),
    ];
  };

  beforeEach(() => {
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
  });

  it("is hidden from regular users", async () => {
    role = "User";
    renderApp("/settings/accounts");

    await screen.findByText(/Welcome to your personal library/);
    fireEvent.click(screen.getByRole("link", { name: "Settings" }));
    await screen.findByText("Scheduled Tasks");
    expect(screen.queryByRole("link", { name: "Accounts" })).toBeNull();
    expect(requests.some((x) => x.url?.endsWith("/accounts"))).toBe(false);
  });

  it("lists accounts by provider, and protects the own one", async () => {
    accounts.push({ id: "e", username: "old", provider: "removed" });
    renderApp("/settings/accounts");

    const local = within(
      await screen.findByRole("region", { name: "KapitelShelf accounts" })
    );
    const external = within(
      await screen.findByRole("region", { name: "Keycloak accounts" })
    );
    const removed = within(
      screen.getByRole("region", { name: "removed accounts" })
    );
    // the own account is highlighted
    const isHighlighted = (name: string): boolean =>
      local.getByText(name).closest(".highlighted-row") !== null;
    await local.findByText("admin (you)");
    expect(isHighlighted("admin (you)")).toBe(true);
    expect(isHighlighted("reader")).toBe(false);
    local.getByRole("button", { name: "Create account" });
    expect(local.queryByText("guest")).toBeNull();
    external.getByText("guest");
    external.getByText("Waiting for approval");
    expect(
      external.queryByRole("button", { name: "Create account" })
    ).toBeNull();
    removed.getByText("old");

    // hidden for the own account
    screen.getByRole("button", { name: "Edit admin" });
    expect(
      screen.queryByRole("button", { name: "More actions for admin" })
    ).toBeNull();

    click("More actions for guest");
    await screen.findByRole("menuitem", { name: "Disable" });
    expect(
      screen.queryByRole("menuitem", { name: "Reset password" })
    ).toBeNull();
  });

  it("moves the status and edit button on mobile", async () => {
    window.matchMedia = vi.fn().mockImplementation((query: string) => ({
      matches: query.includes("max-width"),
      media: query,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      addListener: vi.fn(),
      removeListener: vi.fn(),
    }));
    renderApp("/settings/accounts");

    await screen.findByText("guest");
    screen.getByRole("img", { name: "Waiting for approval" });
    screen.getByRole("img", { name: "Administrator" });
    screen.getByRole("button", { name: "Approve guest" });
    expect(screen.queryByRole("columnheader", { name: "Status" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Edit admin" })).toBeNull();

    // the own account can only be edited
    click("More actions for admin");
    await screen.findByRole("menuitem", { name: "Edit" });
    expect(screen.getAllByRole("menuitem")).toHaveLength(1);
  });

  it("filters accounts", async () => {
    renderApp("/settings/accounts");
    const local = within(
      await screen.findByRole("region", { name: "KapitelShelf accounts" })
    );
    await local.findByText("reader");

    fireEvent.change(local.getByPlaceholderText("Search..."), {
      target: { value: "adm" },
    });
    await waitFor(() => expect(local.queryByText("reader")).toBeNull());
    local.getByText("admin (you)");
  });

  it("approves accounts with a role", async () => {
    renderApp("/settings/accounts");
    await screen.findByText("guest");
    expect(screen.queryByRole("button", { name: "Approve reader" })).toBeNull();

    click("Approve guest");
    fireEvent.mouseDown(screen.getByRole("combobox", { name: "Role" }));
    fireEvent.click(
      await screen.findByRole("option", { name: "Administrator" })
    );
    click("Approve");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    expect(lastRequest("put")).toEqual(["/accounts/c/role", { role: "Admin" }]);
  });

  it("creates accounts", async () => {
    renderApp("/settings/accounts");
    await screen.findByText("reader");

    click("Create account");
    fill("Username", "reader");
    fill("Password", "short");
    click("Create");
    await screen.findByText("Password must have at least 15 characters");
    fill("Password", PASSWORD);
    click("Create");
    await screen.findByText("Username is already taken.");

    fill("Username", "bookworm");
    click("Create");
    await screen.findByText("bookworm");
    expect(lastRequest("post")).toEqual([
      "/accounts",
      { username: "bookworm", password: PASSWORD, role: "User" },
    ]);
  });

  it("only sends the changed details", async () => {
    renderApp("/settings/accounts");
    await screen.findByText("guest");

    click("Edit guest");
    expect(screen.queryByLabelText("Username")).toBeNull();
    expect(
      screen.getByRole("combobox", { name: "Role" }).textContent
    ).toContain("No access");
    fireEvent.mouseDown(screen.getByRole("combobox", { name: "Role" }));
    fireEvent.click(await screen.findByRole("option", { name: "User" }));
    click("Save");
    await waitFor(() => expect(screen.queryByText("Edit guest")).toBeNull());
    expect(lastRequest("put")).toEqual(["/accounts/c/role", { role: "User" }]);

    click("Edit reader");
    fill("Username", "bookworm");
    click("Save");
    await waitFor(() => expect(screen.queryByText("Edit reader")).toBeNull());
    expect(lastRequest("put")).toEqual([
      "/accounts/b",
      { username: "bookworm" },
    ]);
    expect(accountRequests("put")).toHaveLength(2);
  });

  it("disables, enables, resets and deletes accounts", async () => {
    renderApp("/settings/accounts");
    await screen.findByText("reader");

    await clickMore("reader", "Disable");
    click("Disable");
    await screen.findByText("Disabled");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

    await clickMore("reader", "Enable");
    click("Enable");
    await waitFor(() => expect(screen.queryByText("Disabled")).toBeNull());
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

    await clickMore("reader", "Reset password");
    fill("New password", PASSWORD);
    click("Reset password");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    expect(lastRequest("put")).toEqual([
      "/accounts/b/password",
      { newPassword: PASSWORD },
    ]);

    await clickMore("reader", "Delete");
    click("Delete");
    await waitFor(() => expect(screen.queryByText("reader")).toBeNull());
  });

  it("lets users change their own password", async () => {
    role = "User";
    renderApp("/profile");
    fireEvent.click(
      await screen.findByRole("button", { name: "Change password" })
    );

    fill("Current password", "wrong");
    fill("New password", "another long test passphrase");
    fill("Repeat new password", "something else");
    click("Change password");
    await screen.findByText("Passwords do not match");
    fill("Repeat new password", "another long test passphrase");
    click("Change password");
    await screen.findByText("The current password is wrong.");

    fill("Current password", PASSWORD);
    click("Change password");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    expect(lastRequest("put")).toEqual([
      "/auth/password",
      {
        currentPassword: PASSWORD,
        newPassword: "another long test passphrase",
      },
    ]);
  });

  it("offers no password change for external accounts", async () => {
    accountProvider = "keycloak";
    renderApp("/profile");

    await screen.findByRole("heading", { name: "Account" });
    expect(
      screen.queryByRole("button", { name: "Change password" })
    ).toBeNull();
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

describe("mobile app", () => {
  const API_URL_KEY = "kapitelshelf.mobile.api-base-url";
  const VERIFIER_KEY = "kapitelshelf.mobile.login-verifier";
  const API_URL = "https://books.example.com";
  const CALLBACK = "kapitelshelf://auth/callback";

  const returnToApp = (query: string): void =>
    act(() => native.onUrlOpen?.({ url: `${CALLBACK}${query}` }));

  beforeEach(() => {
    vi.spyOn(Capacitor, "getPlatform").mockReturnValue("android");
    localStorage.setItem(API_URL_KEY, API_URL);
    native.launchUrl = undefined;
    native.onUrlOpen = undefined;
    vi.clearAllMocks();
    vi.spyOn(console, "error").mockImplementation(() => undefined);
  });

  afterEach(() => vi.restoreAllMocks());

  it("requires a local login, and sends cookies", async () => {
    renderApp();
    await submitLogin();

    await screen.findByText("Alice");
    expect(requests.every((x) => x.withCredentials === true)).toBe(true);
  });

  it("asks for the backend before the login", async () => {
    localStorage.removeItem(API_URL_KEY);
    renderApp();

    await screen.findByText("Configure Backend");
    expect(requests.some((x) => x.url?.includes("/auth/me"))).toBe(false);
  });

  it("logs in with an external provider in the browser", async () => {
    renderApp();
    fireEvent.click(
      await screen.findByRole("button", { name: "Log in with Keycloak" })
    );
    await waitFor(() => expect(native.open).toHaveBeenCalled());

    // the provider only gets the hash of the verifier
    const verifier = localStorage.getItem(VERIFIER_KEY)!;
    const challenge = createHash("sha256").update(verifier).digest("hex");
    expect(native.open).toHaveBeenCalledWith({
      url: `${API_URL}/auth/providers/keycloak/login?appChallenge=${challenge}`,
    });

    returnToApp("?code=valid");
    await screen.findByText("Alice");
    const request = requests.find((x) => x.url?.endsWith("/auth/app-login"));
    expect(JSON.parse(request?.data as string)).toEqual({
      code: "valid",
      verifier,
    });
    expect(localStorage.getItem(VERIFIER_KEY)).toBeNull();
  });

  it("completes the login after android closed the app", async () => {
    localStorage.setItem(VERIFIER_KEY, "verifier");
    native.launchUrl = `${CALLBACK}?code=valid`;
    renderApp();

    await screen.findByText("Alice");
  });

  it.each([
    ["?code=ApprovalPending", /waiting for approval/],
    ["?code=AccountDisabled", /account is disabled/],
    ["?error=ExternalLoginFailed", /cancelled or has expired/],
  ])("explains the failed external login %s", async (query, message) => {
    localStorage.setItem(VERIFIER_KEY, "verifier");
    renderApp();
    await screen.findByLabelText("Password");

    returnToApp(query);
    await screen.findByText(message);
  });

  it("ignores logins that it did not start", async () => {
    renderApp();
    await screen.findByLabelText("Password");

    returnToApp("?code=valid");
    returnToApp("");
    expect(requests.some((x) => x.url?.endsWith("/auth/app-login"))).toBe(
      false
    );
  });

  it("also logs out of the provider in the browser", async () => {
    session = true;
    providerLogoutUrl = "https://keycloak.example.com/logout";
    renderApp();
    fireEvent.click(await screen.findByRole("button", { name: /Log out/ }));

    await screen.findByLabelText("Password");
    await waitFor(() =>
      expect(native.open).toHaveBeenCalledWith({ url: providerLogoutUrl })
    );
  });

  it.each([false, true])(
    "can change the backend while logged out (offline: %s)",
    async (isOffline) => {
      offline = isOffline;
      localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
      renderApp();
      fireEvent.click(
        await screen.findByRole("button", { name: "Change API URL" })
      );

      await waitFor(() => expect(localStorage.getItem(API_URL_KEY)).toBeNull());
      expect(native.clearAllCookies).toHaveBeenCalled();
      expect(localStorage.getItem(PROFILE_KEY)).toBeNull();
    }
  );

  it("downloads books with the login of the app", async () => {
    session = true;
    localStorage.setItem(PROFILE_KEY, JSON.stringify(PROFILES[0]));
    vi.spyOn(globalThis, "fetch").mockImplementation(
      async () => new Response("cover")
    );
    renderApp("/library/books/1");
    fireEvent.click(await screen.findByRole("button", { name: "Download" }));

    await waitFor(() =>
      expect(native.downloadFile).toHaveBeenCalledWith({
        url: `${API_URL}/books/1/file`,
        path: "file:///Documents/a_b.epub",
      })
    );
  });

  it("only sends the login to the api when loading files", async () => {
    const fetchMock = vi
      .spyOn(globalThis, "fetch")
      .mockImplementation(async () => new Response("x"));
    await UrlToFile(`${API_URL}/books/1/cover`);
    await UrlToFile("https://other.example.com/cover.png");

    expect(fetchMock.mock.calls.map((x) => x[1]?.credentials)).toEqual([
      "include",
      "same-origin",
    ]);
  });
});
