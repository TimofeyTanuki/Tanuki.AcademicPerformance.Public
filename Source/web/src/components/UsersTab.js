import React, { useState, useEffect, useCallback } from 'react';
import { api } from '../services/api';
import { useAuth } from '../context/AuthContext';

export const UsersTab = () => {
  const { user: currentUser } = useAuth();
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [filterRole, setFilterRole] = useState('');

  const loadUsers = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.getUsers(filterRole !== '' ? Number(filterRole) : null);
      if (res.ok) setUsers(await res.json());
    } finally {
      setLoading(false);
    }
  }, [filterRole]);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

  const handleChangeRole = async (targetUser, newRole) => {
    if (targetUser.role === newRole) return;
    if (targetUser.id === currentUser?.id && newRole !== 'Administrator') {
      if (!window.confirm('Снять с себя права администратора?')) return;
    }
    const roleMap = { Student: 0, Teacher: 1, Administrator: 2 };
    const res = await api.updateUserRole(targetUser.id, roleMap[newRole]);
    if (res.ok) {
      loadUsers();
    } else {
      const err = await res.json().catch(() => ({}));
      alert(err.error || 'Ошибка изменения роли');
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between bg-white p-4 rounded-lg border border-slate-200">
        <h2 className="font-bold text-sm text-slate-900">Пользователи и роли</h2>
        <select
          value={filterRole}
          onChange={(e) => setFilterRole(e.target.value)}
          className="border border-slate-300 rounded px-2.5 py-1.5 text-xs bg-white text-slate-700"
        >
          <option value="">Все роли</option>
          <option value="0">Студенты</option>
          <option value="1">Преподаватели</option>
          <option value="2">Администраторы</option>
        </select>
      </div>

      <div className="bg-white border border-slate-200 rounded-lg overflow-hidden">
        <table className="w-full text-left text-xs">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 uppercase tracking-wider">
            <tr>
              <th className="py-2.5 px-3">ID</th>
              <th className="py-2.5 px-3">Имя</th>
              <th className="py-2.5 px-3">Логин / Email</th>
              <th className="py-2.5 px-3">Роль</th>
              <th className="py-2.5 px-3 text-right">Действие</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {loading ? (
              <tr><td colSpan={5} className="py-6 text-center text-slate-400">Загрузка...</td></tr>
            ) : users.length === 0 ? (
              <tr><td colSpan={5} className="py-6 text-center text-slate-400">Пользователи не найдены</td></tr>
            ) : (
              users.map((u) => (
                <tr key={u.id} className="hover:bg-slate-50">
                  <td className="py-2.5 px-3 text-slate-400 font-mono">#{u.id}</td>
                  <td className="py-2.5 px-3 font-medium text-slate-800">
                    {u.firstName || u.lastName ? `${u.lastName || ''} ${u.firstName || ''}`.trim() : '—'}
                  </td>
                  <td className="py-2.5 px-3 text-slate-600">{u.login}</td>
                  <td className="py-2.5 px-3">
                    <span className="font-medium text-slate-700">{u.role}</span>
                  </td>
                  <td className="py-2.5 px-3 text-right">
                    <select
                      value={u.role}
                      onChange={(e) => handleChangeRole(u, e.target.value)}
                      className="border border-slate-300 rounded px-2 py-1 text-xs bg-white text-slate-700"
                    >
                      <option value="Student">Студент</option>
                      <option value="Teacher">Преподаватель</option>
                      <option value="Administrator">Администратор</option>
                    </select>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
};
