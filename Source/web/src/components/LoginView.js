import React, { useEffect, useRef } from 'react';
import { useAuth } from '../context/AuthContext';
import { GraduationCap, AlertCircle } from 'lucide-react';

const GOOGLE_CLIENT_ID =
  process.env.REACT_APP_GOOGLE_CLIENT_ID || '582471384240-r94jgb75lfc6molcluci60i40idkjruc.apps.googleusercontent.com';

export const LoginView = () => {
  const { loginWithGoogle, error, setError } = useAuth();
  const googleBtnRef = useRef(null);

  useEffect(() => {
    const handleCredentialResponse = async (response) => {
      if (response && response.credential) {
        await loginWithGoogle(response.credential);
      }
    };

    const initGoogleGsi = () => {
      if (window.google?.accounts?.id) {
        try {
          window.google.accounts.id.initialize({
            client_id: GOOGLE_CLIENT_ID,
            callback: handleCredentialResponse,
            auto_select: false,
          });

          if (googleBtnRef.current) {
            window.google.accounts.id.renderButton(googleBtnRef.current, {
              theme: 'outline',
              size: 'large',
              shape: 'rectangular',
              width: 280,
              text: 'continue_with',
            });
          }
        } catch (e) {
          console.error(e);
        }
      }
    };

    if (window.google?.accounts) {
      initGoogleGsi();
    } else {
      const timer = setInterval(() => {
        if (window.google?.accounts) {
          clearInterval(timer);
          initGoogleGsi();
        }
      }, 300);
      return () => clearInterval(timer);
    }
  }, [loginWithGoogle]);

  return (
    <div className="min-h-screen bg-slate-50 flex items-center justify-center p-4">
      <div className="w-full max-w-sm bg-white border border-slate-200 rounded-xl p-8 shadow-sm text-center">
        <div className="w-12 h-12 rounded-xl bg-blue-600 flex items-center justify-center text-white mx-auto mb-4">
          <GraduationCap className="w-7 h-7" />
        </div>

        <h1 className="text-xl font-bold text-slate-900 mb-1">Журнал успеваемости</h1>
        <p className="text-xs text-slate-500 mb-6">
          Авторизуйтесь через единый аккаунт Google
        </p>

        {error && (
          <div className="mb-4 p-3 bg-red-50 border border-red-200 rounded-lg text-left text-xs text-red-600">
            <div className="flex items-center gap-1.5 font-medium mb-1">
              <AlertCircle className="w-3.5 h-3.5 flex-shrink-0" />
              <span>Ошибка входа</span>
              <button onClick={() => setError(null)} className="ml-auto text-slate-400 hover:text-slate-600">✕</button>
            </div>
            <div>{error}</div>
          </div>
        )}

        <div className="flex justify-center pt-2">
          <div ref={googleBtnRef} />
        </div>
      </div>
    </div>
  );
};
