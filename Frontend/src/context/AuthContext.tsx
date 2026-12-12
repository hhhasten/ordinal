import { createContext, useContext, useState, useEffect, useCallback, type ReactNode } from "react";

export const LOAD_TIME = 20; // best way to hide bugs
export const LOAD_STYLE: "skeleton" | "spinner" = "skeleton";

export interface BoardConfig {
    id: number;
    title: string;
}

export interface UserInfo {
    id: number;
    email: string;
    username: string;
}

interface AuthContextType {
    token: string | null;
    user: UserInfo | null;
    isAuthenticated: boolean;
    boardsList: BoardConfig[];
    currentBoardId: number | null;
    isLoading: boolean;
    loadStyle: "skeleton" | "spinner";
    setCurrentBoardId: (id: number | null) => void;
    fetchBoards: () => Promise<void>;
    createNewBoard: (title: string) => Promise<void>;
    login: (token: string, user: UserInfo) => void;
    logout: () => void;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);
const API_BASE = "http://localhost:5055/api";
const LAST_BOARD_KEY = "kanban_last_board_id"; // LocalStorage key

export function AuthProvider({ children }: { children: ReactNode }) {
    const [token, setToken] = useState<string | null>(() => localStorage.getItem("token"));
    const [user, setUser] = useState<UserInfo | null>(() => {
        const savedUser = localStorage.getItem("user");
        return savedUser ? JSON.parse(savedUser) : null;
    });

    const [boardsList, setBoardsList] = useState<BoardConfig[]>([]);
    const [currentBoardId, setCurrentBoardId] = useState<number | null>(null);
    
    // NEW: If token exists, we start in loading state to prevent layout flashing
    const [isLoading, setIsLoading] = useState<boolean>(() => !!localStorage.getItem("token"));

    const isAuthenticated = !!token;

    const handleSetCurrentBoardId = (id: number | null) => {
        setCurrentBoardId(id);
        if (id === null) {
            localStorage.setItem(LAST_BOARD_KEY, "local");
        } else {
            localStorage.setItem(LAST_BOARD_KEY, id.toString());
        }
    };

    const fetchBoards = useCallback(async () => {
        if (!token) return;
        try {
            const res = await fetch(`${API_BASE}/boards`, {
                headers: { "Authorization": `Bearer ${token}` }
            });
            if (res.ok) {
                const boards: BoardConfig[] = await res.json();
                setBoardsList(boards);
            }
        } catch (err) {
            console.error("Failed to fetch boards list:", err);
        }
    }, [token]);

    // Effect 1: Initial startup data loading orchestration
    useEffect(() => {
        if (isAuthenticated) {
            const loadInitialData = async () => {
                try {
                    const res = await fetch(`${API_BASE}/boards`, {
                        headers: { "Authorization": `Bearer ${token}` }
                    });
                    if (res.ok) {
                        const boards: BoardConfig[] = await res.json();
                        setBoardsList(boards);
                        
                        const savedBoardId = localStorage.getItem(LAST_BOARD_KEY);
                        if (savedBoardId === "local") {
                            setCurrentBoardId(null);
                        } else if (savedBoardId && boards.some(b => b.id === Number(savedBoardId))) {
                            setCurrentBoardId(Number(savedBoardId));
                        } else if (boards.length > 0) {
                            setCurrentBoardId(boards[0].id);
                        } else {
                            setCurrentBoardId(null);
                        }
                    }
                } catch (err) {
                    console.error("Failed to load initial boards:", err);
                } finally {
                    // Исполняем задержку строго из нашей константы LOAD_TIME
                    setTimeout(() => {
                        setIsLoading(false);
                    }, LOAD_TIME);
                }
            };
            loadInitialData();
        } else {
            setBoardsList([]);
            setCurrentBoardId(null);
            setIsLoading(false);
        }
    }, [isAuthenticated, token]);

    const login = async (newToken: string, newUser: UserInfo) => {
        setIsLoading(true);
        localStorage.setItem("token", newToken);
        localStorage.setItem("user", JSON.stringify(newUser));
        setToken(newToken);
        setUser(newUser);

        try {
            const res = await fetch(`${API_BASE}/boards`, {
                headers: { "Authorization": `Bearer ${newToken}` }
            });
            if (res.ok) {
                const boards: BoardConfig[] = await res.json();
                setBoardsList(boards);
                if (boards.length > 0) {
                    setCurrentBoardId(boards[0].id);
                    localStorage.setItem(LAST_BOARD_KEY, boards[0].id.toString());
                }
            }
        } catch (err) {
            console.error("Failed to fetch boards during login:", err);
        } finally {
            setIsLoading(false);
        }
    };

    const logout = () => {
        localStorage.removeItem("token");
        localStorage.removeItem("user");
        localStorage.removeItem(LAST_BOARD_KEY);
        setToken(null);
        setUser(null);
        setBoardsList([]);
        setCurrentBoardId(null);
        setIsLoading(false);
    };

    return (
        <AuthContext.Provider value={{ 
            token, 
            user, 
            isAuthenticated, 
            boardsList, 
            currentBoardId, 
            isLoading,
            loadStyle: LOAD_STYLE,
            setCurrentBoardId: handleSetCurrentBoardId, // Using custom storage sync proxy
            fetchBoards,
            createNewBoard: async (title) => {
                if (!token) return;
                const res = await fetch(`${API_BASE}/boards`, {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                        "Authorization": `Bearer ${token}`
                    },
                    body: JSON.stringify({ title })
                });
                if (res.ok) {
                    const newBoard: BoardConfig = await res.json();
                    setBoardsList((prev) => [...prev, newBoard]);
                    setCurrentBoardId(newBoard.id);
                    localStorage.setItem(LAST_BOARD_KEY, newBoard.id.toString());
                }
            },
            login, 
            logout 
        }}>
            {children}
        </AuthContext.Provider>
    );
}

export function useAuth() {
    const context = useContext(AuthContext);
    if (!context) throw new Error("useAuth must be used inside AuthProvider");
    return context;
}