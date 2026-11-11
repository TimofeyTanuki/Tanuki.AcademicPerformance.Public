import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import { api } from '../services/api';

const AuthContext = createContext(null);

export const AuthProvider = ({ children }) => {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  const fetchCurrentUser = useCallback(async () => {
    const token = api.getToken();
    if (!token) {
      setUser(null);
      setLoading(false);
      return;
    }

    try {
      const res = await api.getMe();
      if (res.ok) {
        const userData = await res.json();
        setUser(userData);
        localStorage.setItem('user_info', JSON.stringify(userData));
        setError(null);
      } else {
        api.clearTokens();
        setUser(null);
      }
    } catch (err) {
      console.error('Ошибка загрузки профиля:', err);
      
      const cached = localStorage.getItem('user_info');
      if (cached) {
        try {
          setUser(JSON.parse(cached));
        } catch {
          setUser(null);
        }
      } else {
        setUser(null);
      }
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchCurrentUser();
  }, [fetchCurrentUser]);

  const loginWithGoogle = async (idToken) => {
    setLoading(true);
    setError(null);
    try {
      const res = await api.loginGoogle(idToken);
      if (!res.ok) {
        const errData = await res.json().catch(() => ({}));
        throw new Error(errData.error || 'Ошибка входа через Google');
      }

      const data = await res.json();
      api.setTokens(data.accessToken, data.refreshToken);
      await fetchCurrentUser();
      return true;
    } catch (err) {
      console.error('Ошибка авторизации:', err);
      setError(err.message);
      setLoading(false);
      return false;
    }
  };

  const logout = async () => {
    try {
      await api.revoke();
    } catch (err) {
      console.warn('Ошибка при отзыве токена:', err);
    } finally {
      api.clearTokens();
      setUser(null);
    }
  };

  const reloadUser = async () => {
    await fetchCurrentUser();
  };

  const isStudent = user?.role === 'Student';
  const isTeacher = user?.role === 'Teacher';
  const isAdmin = user?.role === 'Administrator';
  const isStaff = isTeacher || isAdmin;

  return (
    <AuthContext.Provider
      value={{
        user,
        loading,
        error,
        setError,
        loginWithGoogle,
        logout,
        reloadUser,
        isStudent,
        isTeacher,
        isAdmin,
        isStaff,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => useContext(AuthContext);
