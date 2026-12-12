import { useState } from "react";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from "@/components/ui/dialog";
import { useAuth, type UserInfo } from "../context/AuthContext";

// ─── Types ────────────────────────────────────────────────────────────────────

interface AuthModalProps {
    open: boolean;
    onClose: () => void;
}

type Mode = "login" | "register";

interface FormState {
    email: string;
    username: string;
    password: string;
}

interface LoginResponse {
    token: string;
    user: UserInfo;
}

interface ApiProblemDetails {
    title?: string;
    detail?: string;
}

// ─── Constants ────────────────────────────────────────────────────────────────

const API_AUTH = "http://localhost:5055/api/auth";
const INITIAL_FORM: FormState = { email: "", username: "", password: "" };

// ─── Helpers ──────────────────────────────────────────────────────────────────

async function apiPost<T>(url: string, body: object): Promise<T> {
    const res = await fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
    });
    if (!res.ok) {
        const data = (await res.json().catch(() => null)) as ApiProblemDetails | null;
        throw new Error(data?.detail ?? data?.title ?? "Request failed");
    }
    return res.json();
}

// ─── Component ────────────────────────────────────────────────────────────────

export function AuthModal({ open, onClose }: AuthModalProps) {
    const { login } = useAuth();

    const [mode,    setMode]    = useState<Mode>("login");
    const [form,    setForm]    = useState<FormState>(INITIAL_FORM);
    const [error,   setError]   = useState<string | null>(null);
    const [loading, setLoading] = useState(false);

    const isRegister = mode === "register";

    const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        setForm((prev) => ({ ...prev, [e.target.name]: e.target.value }));
        setError(null);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setLoading(true);
        setError(null);

        try {
            if (isRegister) {
                await apiPost(`${API_AUTH}/register`, {
                    email: form.email,
                    username: form.username,
                    password: form.password,
                });
            }

            const { token, user } = await apiPost<LoginResponse>(
                `${API_AUTH}/login`,
                { email: form.email, password: form.password }
            );

            await login(token, user);
            onClose();
        } catch (err) {
            setError(err instanceof Error ? err.message : "Something went wrong");
        } finally {
            setLoading(false);
        }
    };

    const switchMode = () => {
        setMode((m) => (m === "login" ? "register" : "login"));
        setError(null);
    };

    return (
        <Dialog open={open} onOpenChange={(o) => !o && onClose()}>
            <DialogContent className="sm:max-w-[400px] overflow-hidden">
                <DialogHeader>
                    <DialogTitle className="transition-all duration-300">
                        {isRegister ? "Create an account" : "Welcome back"}
                    </DialogTitle>
                    <DialogDescription>
                        {isRegister
                            ? "Fill in the details to create your account."
                            : "Sign in to access your boards."}
                    </DialogDescription>
                </DialogHeader>

                <form onSubmit={handleSubmit} className="flex flex-col gap-3 mt-2">
                    <input
                        name="email"
                        type="email"
                        placeholder="Email"
                        value={form.email}
                        onChange={handleChange}
                        required
                        className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm outline-none focus:ring-2 focus:ring-primary/40 transition-colors"
                    />

                    {/* Username field — slides in/out on mode switch */}
                    <div
                        className="overflow-hidden transition-all duration-300 ease-in-out"
                        style={{ maxHeight: isRegister ? "48px" : "0px", opacity: isRegister ? 1 : 0 }}
                    >
                        <input
                            name="username"
                            type="text"
                            placeholder="Username"
                            value={form.username}
                            onChange={handleChange}
                            required={isRegister}
                            tabIndex={isRegister ? 0 : -1}
                            className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm outline-none focus:ring-2 focus:ring-primary/40 transition-colors"
                        />
                    </div>

                    <input
                        name="password"
                        type="password"
                        placeholder="Password"
                        value={form.password}
                        onChange={handleChange}
                        required
                        className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm outline-none focus:ring-2 focus:ring-primary/40 transition-colors"
                    />

                    {/* Error message — slides in */}
                    <div
                        className="overflow-hidden transition-all duration-200 ease-in-out"
                        style={{ maxHeight: error ? "32px" : "0px", opacity: error ? 1 : 0 }}
                    >
                        <p className="text-xs text-destructive">{error}</p>
                    </div>

                    <button
                        type="submit"
                        disabled={loading}
                        className="w-full rounded-md bg-primary px-4 py-2 text-sm font-medium text-primary-foreground hover:bg-primary/90 disabled:opacity-50 transition-all duration-300"
                    >
                        <span className="transition-all duration-300">
                            {loading ? "Loading..." : isRegister ? "Create an account" : "Sign in"}
                        </span>
                    </button>
                </form>

                <p className="text-center text-xs text-muted-foreground mt-1">
                    {isRegister ? "Already have an account?" : "Don't have an account?"}{" "}
                    <button
                        type="button"
                        onClick={switchMode}
                        className="text-primary hover:underline transition-colors"
                    >
                        {isRegister ? "Sign in" : "Sign up"}
                    </button>
                </p>
            </DialogContent>
        </Dialog>
    );
}
