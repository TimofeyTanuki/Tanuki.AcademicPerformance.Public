import React, { useState, useEffect, useCallback } from 'react';
import { api } from '../services/api';
import { useAuth } from '../context/AuthContext';
import { Plus, Trash2 } from 'lucide-react';

export const SubjectsTab = () => {
  const { isAdmin } = useAuth();
  const [subjects, setSubjects] = useState([]);
  const [allTeachers, setAllTeachers] = useState([]);
  const [allStudents, setAllStudents] = useState([]);
  const [loading, setLoading] = useState(true);

  
  const [showAddModal, setShowAddModal] = useState(false);
  const [name, setName] = useState('');

  
  const [assignTeacherSubject, setAssignTeacherSubject] = useState(null);
  const [selectedTeacherId, setSelectedTeacherId] = useState('');

  
  const [assignStudentSubject, setAssignStudentSubject] = useState(null);
  const [selectedStudentId, setSelectedStudentId] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const [sRes, tRes, stRes] = await Promise.all([
        api.getSubjects(),
        isAdmin ? api.getUsers(1) : Promise.resolve(null), 
        isAdmin ? api.getUsers(0) : Promise.resolve(null), 
      ]);
      if (sRes.ok) setSubjects(await sRes.json());
      if (tRes && tRes.ok) {
        const t = await tRes.json();
        setAllTeachers(t);
        if (t.length > 0 && !selectedTeacherId) setSelectedTeacherId(t[0].id);
      }
      if (stRes && stRes.ok) {
        const st = await stRes.json();
        setAllStudents(st);
        if (st.length > 0 && !selectedStudentId) setSelectedStudentId(st[0].id);
      }
    } finally {
      setLoading(false);
    }
  }, [isAdmin, selectedTeacherId, selectedStudentId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreate = async (e) => {
    e.preventDefault();
    if (!name.trim()) return;
    const res = await api.createSubject(name.trim());
    if (res.ok) {
      setShowAddModal(false);
      setName('');
      loadData();
    }
  };

  const handleDelete = async (id) => {
    if (!window.confirm('Удалить предмет со всеми занятиями и расписанием?')) return;
    const res = await api.deleteSubject(id);
    if (res.ok) loadData();
  };

  const handleAssignTeacher = async (e) => {
    e.preventDefault();
    if (!assignTeacherSubject || !selectedTeacherId) return;
    const res = await api.assignTeacher(assignTeacherSubject.id, selectedTeacherId);
    if (res.ok) {
      setAssignTeacherSubject(null);
      loadData();
    } else {
      const err = await res.json().catch(() => ({}));
      alert(err.error || 'Ошибка назначения');
    }
  };

  const handleUnassignTeacher = async (subId, teachId) => {
    if (!window.confirm('Отвязать преподавателя?')) return;
    const res = await api.unassignTeacher(subId, teachId);
    if (res.ok) loadData();
  };

  const handleAssignStudent = async (e) => {
    e.preventDefault();
    if (!assignStudentSubject || !selectedStudentId) return;
    const res = await api.assignStudent(assignStudentSubject.id, selectedStudentId);
    if (res.ok) {
      setAssignStudentSubject(null);
      loadData();
    } else {
      const err = await res.json().catch(() => ({}));
      alert(err.error || 'Ошибка привязки студента');
    }
  };

  const handleUnassignStudent = async (subId, stId) => {
    if (!window.confirm('Отвязать студента от предмета?')) return;
    const res = await api.unassignStudent(subId, stId);
    if (res.ok) loadData();
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between bg-white p-4 rounded-lg border border-slate-200">
        <div>
          <h2 className="font-bold text-sm text-slate-900">
            {isAdmin ? 'Все учебные дисциплины' : 'Мои дисциплины'}
          </h2>
          <p className="text-[11px] text-slate-400">
            {isAdmin ? 'Управление предметами и привязкой пользователей' : 'Список привязанных к вам предметов'}
          </p>
        </div>
        {isAdmin && (
          <button
            onClick={() => setShowAddModal(true)}
            className="flex items-center gap-1.5 bg-blue-600 hover:bg-blue-700 text-white text-xs font-medium px-3 py-1.5 rounded transition"
          >
            <Plus className="w-3.5 h-3.5" />
            <span>Добавить предмет</span>
          </button>
        )}
      </div>

      {loading ? (
        <div className="text-center py-8 text-xs text-slate-500">Загрузка...</div>
      ) : subjects.length === 0 ? (
        <div className="bg-white border border-slate-200 rounded-lg p-8 text-center text-xs text-slate-500">
          {isAdmin ? 'Предметов пока нет. Нажмите «Добавить предмет».' : 'Вам пока не назначены дисциплины.'}
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
          {subjects.map((s) => (
            <div
              key={s.id}
              className="bg-white border border-slate-200 rounded-lg p-4 space-y-3 flex flex-col justify-between"
            >
              <div>
                <div className="flex items-start justify-between">
                  <span className="font-semibold text-sm text-slate-900">{s.name}</span>
                  {isAdmin && (
                    <button
                      onClick={() => handleDelete(s.id)}
                      className="text-slate-400 hover:text-red-600 p-1"
                    >
                      <Trash2 className="w-4 h-4" />
                    </button>
                  )}
                </div>

                {}
                <div className="pt-2 text-xs text-slate-600 space-y-1">
                  <div className="font-medium text-slate-400 flex items-center justify-between">
                    <span>Преподаватели:</span>
                    {isAdmin && (
                      <button
                        onClick={() => setAssignTeacherSubject(s)}
                        className="text-blue-600 hover:text-blue-700 text-[11px]"
                      >
                        + Добавить
                      </button>
                    )}
                  </div>
                  {s.teachers?.length > 0 ? (
                    s.teachers.map((t) => (
                      <div key={t.id} className="flex items-center justify-between bg-slate-50 p-1.5 rounded border border-slate-100">
                        <span>{t.lastName || t.firstName ? `${t.lastName || ''} ${t.firstName || ''}`.trim() : t.login}</span>
                        {isAdmin && (
                          <button
                            onClick={() => handleUnassignTeacher(s.id, t.id)}
                            className="text-slate-400 hover:text-red-600 text-xs px-1"
                          >
                            ×
                          </button>
                        )}
                      </div>
                    ))
                  ) : (
                    <span className="italic text-slate-400">Не назначены</span>
                  )}
                </div>

                {}
                {isAdmin && (
                  <div className="pt-2 text-xs text-slate-600 space-y-1">
                    <div className="font-medium text-slate-400 flex items-center justify-between">
                      <span>Привязанные студенты ({s.students?.length || 0}):</span>
                      <button
                        onClick={() => setAssignStudentSubject(s)}
                        className="text-blue-600 hover:text-blue-700 text-[11px]"
                      >
                        + Привязать
                      </button>
                    </div>
                    {s.students?.length > 0 ? (
                      <div className="max-h-24 overflow-y-auto space-y-1 pr-1">
                        {s.students.map((st) => (
                          <div key={st.id} className="flex items-center justify-between bg-slate-50 p-1 rounded border border-slate-100 text-[11px]">
                            <span className="truncate pr-1">
                              {st.lastName || st.firstName ? `${st.lastName || ''} ${st.firstName || ''}`.trim() : st.login}
                            </span>
                            <button
                              onClick={() => handleUnassignStudent(s.id, st.id)}
                              className="text-slate-400 hover:text-red-600 px-1"
                            >
                              ×
                            </button>
                          </div>
                        ))}
                      </div>
                    ) : (
                      <span className="italic text-slate-400">Студенты не привязаны</span>
                    )}
                  </div>
                )}
              </div>
            </div>
          ))}
        </div>
      )}

      {}
      {showAddModal && (
        <div className="fixed inset-0 !mt-0 bg-black/40 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-lg p-5 w-full max-w-sm border border-slate-200 shadow-lg space-y-4">
            <h3 className="font-bold text-sm text-slate-900">Новый предмет</h3>
            <form onSubmit={handleCreate} className="space-y-3">
              <div>
                <label className="block text-xs text-slate-600 mb-1">Название</label>
                <input
                  type="text"
                  required
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="Например: Архитектура систем"
                  className="w-full border border-slate-300 rounded p-2 text-xs"
                />
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowAddModal(false)}
                  className="px-3 py-1.5 text-xs text-slate-600 hover:bg-slate-100 rounded"
                >
                  Отмена
                </button>
                <button
                  type="submit"
                  className="px-3 py-1.5 text-xs bg-blue-600 hover:bg-blue-700 text-white font-medium rounded"
                >
                  Создать
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {}
      {assignTeacherSubject && (
        <div className="fixed inset-0 !mt-0 bg-black/40 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-lg p-5 w-full max-w-sm border border-slate-200 shadow-lg space-y-4">
            <h3 className="font-bold text-sm text-slate-900">
              Преподаватель: {assignTeacherSubject.name}
            </h3>
            <form onSubmit={handleAssignTeacher} className="space-y-3">
              <div>
                <label className="block text-xs text-slate-600 mb-1">Выберите преподавателя</label>
                {allTeachers.length === 0 ? (
                  <p className="text-xs text-amber-600">Нет преподавателей</p>
                ) : (
                  <select
                    value={selectedTeacherId}
                    onChange={(e) => setSelectedTeacherId(e.target.value)}
                    className="w-full border border-slate-300 rounded p-2 text-xs"
                  >
                    {allTeachers.map((t) => (
                      <option key={t.id} value={t.id}>
                        {t.lastName || t.firstName ? `${t.lastName || ''} ${t.firstName || ''}`.trim() : t.login}
                      </option>
                    ))}
                  </select>
                )}
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setAssignTeacherSubject(null)}
                  className="px-3 py-1.5 text-xs text-slate-600 hover:bg-slate-100 rounded"
                >
                  Отмена
                </button>
                <button
                  type="submit"
                  disabled={allTeachers.length === 0}
                  className="px-3 py-1.5 text-xs bg-blue-600 hover:bg-blue-700 disabled:opacity-50 text-white font-medium rounded"
                >
                  Назначить
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {}
      {assignStudentSubject && (
        <div className="fixed inset-0 !mt-0 bg-black/40 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-lg p-5 w-full max-w-sm border border-slate-200 shadow-lg space-y-4">
            <h3 className="font-bold text-sm text-slate-900">
              Привязать студента: {assignStudentSubject.name}
            </h3>
            <form onSubmit={handleAssignStudent} className="space-y-3">
              <div>
                <label className="block text-xs text-slate-600 mb-1">Выберите студента</label>
                {allStudents.length === 0 ? (
                  <p className="text-xs text-amber-600">Нет студентов</p>
                ) : (
                  <select
                    value={selectedStudentId}
                    onChange={(e) => setSelectedStudentId(e.target.value)}
                    className="w-full border border-slate-300 rounded p-2 text-xs"
                  >
                    {allStudents.map((st) => (
                      <option key={st.id} value={st.id}>
                        {st.lastName || st.firstName ? `${st.lastName || ''} ${st.firstName || ''}`.trim() : st.login}
                      </option>
                    ))}
                  </select>
                )}
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setAssignStudentSubject(null)}
                  className="px-3 py-1.5 text-xs text-slate-600 hover:bg-slate-100 rounded"
                >
                  Отмена
                </button>
                <button
                  type="submit"
                  disabled={allStudents.length === 0}
                  className="px-3 py-1.5 text-xs bg-blue-600 hover:bg-blue-700 disabled:opacity-50 text-white font-medium rounded"
                >
                  Привязать
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
