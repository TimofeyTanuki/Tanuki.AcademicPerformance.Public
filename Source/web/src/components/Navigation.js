import React from 'react';
import { useAuth } from '../context/AuthContext';
import { LogOut } from 'lucide-react';

export const Navigation = ({ activeTab, setActiveTab }) => {
  const { user, logout, isStudent, isAdmin } = useAuth();

  const roleText =
    user?.role === 'Administrator'
      ? 'Администратор'
      : user?.role === 'Teacher'
      ? 'Преподаватель'
      : 'Студент';

  const tabs = [
    { id: 'debts', label: isStudent ? 'Мои долги' : 'Долги студентов', show: true },
    { id: 'retakes', label: 'Заявки на пересдачу', show: true },
    { id: 'schedules', label: 'Расписание', show: true },
    { id: 'lessons', label: 'Журнал занятий', show: true },
    { id: 'subjects', label: 'Предметы', show: true },
    { id: 'users', label: 'Пользователи', show: isAdmin },
    { id: 'support', label: 'Помощь', show: true },
  ];

  return (
    <header className="bg-white border-b border-slate-200 sticky top-0 z-30">
      <div className="max-w-6xl mx-auto px-4">
        <div className="flex items-center justify-between h-14">
          <div className="flex items-center gap-2">
            <span className="font-bold text-slate-900 text-base">Журнал</span>
            <span className="text-xs bg-slate-100 text-slate-600 px-2 py-0.5 rounded font-medium">
              {roleText}
            </span>
          </div>

          <div className="flex items-center gap-3">
            <span className="text-xs text-slate-600 hidden sm:inline">
              {user?.firstName ? `${user.firstName} ${user?.lastName || ''}`.trim() : user?.login}
            </span>
            <button
              onClick={logout}
              className="text-xs text-slate-500 hover:text-red-600 flex items-center gap-1 p-1"
              title="Выйти"
            >
              <LogOut className="w-4 h-4" />
              <span className="hidden sm:inline">Выход</span>
            </button>
          </div>
        </div>

        {}
        <div className="flex space-x-1 overflow-x-auto pb-2 -mb-px">
          {tabs
            .filter((t) => t.show)
            .map((t) => (
              <button
                key={t.id}
                onClick={() => setActiveTab(t.id)}
                className={`text-xs sm:text-sm px-3 py-1.5 rounded-md font-medium whitespace-nowrap transition-colors ${
                  activeTab === t.id
                    ? 'bg-blue-50 text-blue-700 font-semibold'
                    : 'text-slate-600 hover:text-slate-900 hover:bg-slate-50'
                }`}
              >
                {t.label}
              </button>
            ))}
        </div>
      </div>
    </header>
  );
};
