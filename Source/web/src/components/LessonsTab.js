import React, { useState, useEffect, useCallback } from 'react';
import { api } from '../services/api';
import { useAuth } from '../context/AuthContext';
import { Plus, Trash2, Calendar } from 'lucide-react';

export const LessonsTab = () => {
  const { isStaff, user } = useAuth();
  const [subjects, setSubjects] = useState([]);
  const [selectedSubjectId, setSelectedSubjectId] = useState('');
  const [lessons, setLessons] = useState([]);
  const [students, setStudents] = useState([]);
  const [loading, setLoading] = useState(true);

  
  const [showAddModal, setShowAddModal] = useState(false);
  const [isDebtful, setIsDebtful] = useState(true);
  const [lessonDateTime, setLessonDateTime] = useState('');
  const [savingLesson, setSavingLesson] = useState(false);

  
  const [activeCell, setActiveCell] = useState(null); 
  const [gradeVal, setGradeVal] = useState(4);
  const [savingGrade, setSavingGrade] = useState(false);

  
  useEffect(() => {
    const fetchSubjects = async () => {
      try {
        const res = await api.getSubjects();
        if (res.ok) {
          const list = await res.json();
          setSubjects(list);
          if (list.length > 0) {
            setSelectedSubjectId((prev) => prev || String(list[0].id));
          }
        }
      } catch (err) {
        console.error(err);
      }
    };
    fetchSubjects();
  }, []);

  
  const loadSubjectData = useCallback(async () => {
    if (!selectedSubjectId) return;
    setLoading(true);
    try {
      const requests = [
        api.getLessons(Number(selectedSubjectId)),
        api.request(`/subjects/${selectedSubjectId}`),
      ];

      if (isStaff) {
        requests.push(api.getUsers(0));
      }

      const [lessRes, subjDetailsRes, allStudentsRes] = await Promise.all(requests);

      if (lessRes.ok) {
        const list = await lessRes.json();
        list.sort((a, b) => new Date(a.createdAt).getTime() - new Date(b.createdAt).getTime());
        setLessons(list);
      }

      let studentList = [];
      if (subjDetailsRes.ok) {
        const subjDetails = await subjDetailsRes.json();
        if (subjDetails.students && subjDetails.students.length > 0) {
          studentList = subjDetails.students;
        }
      }

      if (studentList.length === 0 && allStudentsRes && allStudentsRes.ok) {
        studentList = await allStudentsRes.json();
      }

      if (!isStaff && user) {
        studentList = studentList.filter((s) => s.id === user.id);
        if (studentList.length === 0) {
          studentList = [
            {
              id: user.id,
              login: user.login,
              firstName: user.firstName,
              lastName: user.lastName,
            },
          ];
        }
      }

      setStudents(studentList);
    } catch (err) {
      console.error(err);
    } finally {
      setLoading(false);
    }
  }, [selectedSubjectId, isStaff, user]);

  useEffect(() => {
    loadSubjectData();
  }, [loadSubjectData]);

  
  const handleCreateLesson = async (e) => {
    e.preventDefault();
    if (!selectedSubjectId) return;

    setSavingLesson(true);
    try {
      const isoTime = lessonDateTime ? new Date(lessonDateTime).toISOString() : null;
      const res = await api.createLesson(selectedSubjectId, isDebtful, isoTime);
      if (res.ok) {
        setShowAddModal(false);
        setLessonDateTime('');
        loadSubjectData();
      } else {
        const err = await res.json().catch(() => ({}));
        alert(err.error || 'Ошибка при добавлении занятия');
      }
    } finally {
      setSavingLesson(false);
    }
  };

  
  const handleDeleteLesson = async (lessonId) => {
    if (!window.confirm('Удалить занятие и все выставленные за него оценки?')) return;
    const res = await api.deleteLesson(lessonId);
    if (res.ok) {
      loadSubjectData();
    } else {
      alert('Не удалось удалить занятие');
    }
  };

  
  const handleToggleDebtful = async (lesson) => {
    const nextVal = !lesson.isDebtful;
    
    setLessons((prev) =>
      prev.map((l) => (l.id === lesson.id ? { ...l, isDebtful: nextVal } : l))
    );

    try {
      const res = await api.updateLesson(lesson.id, nextVal);
      if (!res.ok) {
        
        setLessons((prev) =>
          prev.map((l) => (l.id === lesson.id ? { ...l, isDebtful: !nextVal } : l))
        );
        const err = await res.json().catch(() => ({}));
        alert(err.error || 'Не удалось изменить тип занятия');
      }
    } catch (err) {
      setLessons((prev) =>
        prev.map((l) => (l.id === lesson.id ? { ...l, isDebtful: !nextVal } : l))
      );
      alert('Ошибка при смене типа занятия');
    }
  };

  
  const handleSaveGrade = async (e) => {
    e.preventDefault();
    if (!activeCell) return;
    setSavingGrade(true);
    try {
      const res = await api.setGrade(activeCell.lessonId, activeCell.studentId, gradeVal);
      if (res.ok) {
        setActiveCell(null);
        loadSubjectData();
      } else {
        const err = await res.json().catch(() => ({}));
        alert(err.error || 'Ошибка выставления оценки');
      }
    } finally {
      setSavingGrade(false);
    }
  };

  const handleOpenAddModal = () => {
    
    const now = new Date();
    now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
    setLessonDateTime(now.toISOString().slice(0, 16));
    setIsDebtful(true);
    setShowAddModal(true);
  };

  const selectedSubject = subjects.find((s) => String(s.id) === String(selectedSubjectId));

  return (
    <div className="space-y-4">
      {}
      <div className="flex flex-wrap items-center justify-between gap-3 bg-white p-4 rounded-lg border border-slate-200">
        <div className="flex items-center gap-3">
          <label className="text-xs font-semibold text-slate-700">Дисциплина:</label>
          <select
            value={selectedSubjectId}
            onChange={(e) => setSelectedSubjectId(e.target.value)}
            className="border border-slate-300 rounded px-3 py-1.5 text-xs bg-white text-slate-800 font-medium focus:outline-none focus:border-blue-500"
          >
            {subjects.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </select>
        </div>

        {isStaff && selectedSubjectId && (
          <button
            onClick={handleOpenAddModal}
            className="flex items-center gap-1.5 bg-blue-600 hover:bg-blue-700 text-white text-xs font-medium px-3.5 py-1.5 rounded transition"
          >
            <Plus className="w-3.5 h-3.5" />
            <span>Добавить занятие</span>
          </button>
        )}
      </div>

      {}
      {loading ? (
        <div className="text-center py-10 text-xs text-slate-500">Загрузка журнала...</div>
      ) : !selectedSubjectId ? (
        <div className="bg-white border border-slate-200 rounded-lg p-8 text-center text-xs text-slate-500">
          Выберите предмет для просмотра таблицы успеваемости.
        </div>
      ) : (
        <div className="bg-white border border-slate-200 rounded-lg shadow-sm">
          <div className="overflow-x-auto max-w-full">
            <table className="text-left border-collapse text-xs whitespace-nowrap min-w-full">
              <thead>
                <tr className="bg-slate-50 border-b border-slate-200 text-slate-600">
                  <th className="py-3 px-4 font-semibold w-52 min-w-[200px] max-w-[220px] sticky left-0 bg-slate-50 z-20 border-r border-slate-200 shadow-[2px_0_5px_-2px_rgba(0,0,0,0.05)]">
                    Студент
                  </th>

                  {lessons.length === 0 ? (
                    <th className="py-3 px-4 font-normal text-slate-400 italic">
                      Занятий пока нет. Нажмите «Добавить занятие».
                    </th>
                  ) : (
                    lessons.map((lesson) => {
                      const d = new Date(lesson.createdAt);
                      const dateShort = d.toLocaleDateString('ru-RU', {
                        day: '2-digit',
                        month: '2-digit',
                      });
                      const timeShort = d.toLocaleTimeString('ru-RU', {
                        hour: '2-digit',
                        minute: '2-digit',
                      });

                      return (
                        <th
                          key={lesson.id}
                          className="py-2.5 px-3 font-semibold text-center w-28 min-w-[110px] max-w-[110px] border-r border-slate-200 last:border-r-0 group relative select-none"
                        >
                          <div className="text-slate-900 font-bold text-xs">{dateShort}</div>
                          <div className="text-[10px] text-slate-500 font-normal">{timeShort}</div>
                          <div className="mt-0.5">
                            {isStaff ? (
                              <button
                                type="button"
                                onClick={() => handleToggleDebtful(lesson)}
                                className={`text-[9px] px-1.5 py-0.5 rounded font-medium transition cursor-pointer border ${
                                  lesson.isDebtful
                                    ? 'bg-amber-100 text-amber-800 border-amber-300 hover:bg-amber-200'
                                    : 'bg-slate-100 text-slate-500 border-slate-300 hover:bg-slate-200'
                                }`}
                                title="Нажмите, чтобы переключить тип занятия (Долг / Обычное)"
                              >
                                {lesson.isDebtful ? 'Долг' : 'Обычное'}
                              </button>
                            ) : (
                              <span
                                className={`text-[9px] px-1.5 py-0.5 rounded font-medium border ${
                                  lesson.isDebtful
                                    ? 'bg-amber-100 text-amber-800 border-amber-200'
                                    : 'bg-slate-100 text-slate-500 border-slate-200'
                                }`}
                                title={lesson.isDebtful ? 'Влияет на долг' : 'Обычное занятие'}
                              >
                                {lesson.isDebtful ? 'Долг' : 'Обычное'}
                              </span>
                            )}
                          </div>

                          {}
                          {isStaff && (
                            <button
                              onClick={() => handleDeleteLesson(lesson.id)}
                              title="Удалить занятие"
                              className="absolute top-1 right-1 opacity-0 group-hover:opacity-100 p-1 text-slate-400 hover:text-red-600 transition"
                            >
                              <Trash2 className="w-3.5 h-3.5" />
                            </button>
                          )}
                        </th>
                      );
                    })
                  )}
                </tr>
              </thead>

              <tbody className="divide-y divide-slate-100">
                {students.length === 0 ? (
                  <tr>
                    <td colSpan={Math.max(2, lessons.length + 1)} className="py-6 text-center text-slate-400">
                      Студенты не найдены.
                    </td>
                  </tr>
                ) : (
                  students.map((student) => {
                    const studentName =
                      student.lastName || student.firstName
                        ? `${student.lastName || ''} ${student.firstName || ''}`.trim()
                        : student.login;

                    return (
                      <tr key={student.id} className="hover:bg-slate-50/80 transition-colors">
                        {}
                        <td className="py-2.5 px-4 font-medium text-slate-800 sticky left-0 bg-white border-r border-slate-200 z-10 truncate w-52 min-w-[200px] max-w-[220px] shadow-[2px_0_5px_-2px_rgba(0,0,0,0.05)]">
                          <span title={student.login}>{studentName}</span>
                        </td>

                        {}
                        {lessons.length === 0 ? (
                          <td className="py-2.5 px-4 text-slate-300">—</td>
                        ) : (
                          lessons.map((lesson) => {
                            const gradeObj = lesson.grades?.find((g) => g.studentId === student.id);
                            const gradeValue = gradeObj?.value;

                            return (
                              <td
                                key={`${student.id}-${lesson.id}`}
                                className="py-1.5 px-2 text-center border-r border-slate-100 last:border-r-0 w-28 min-w-[110px] max-w-[110px]"
                              >
                                {isStaff ? (
                                  <button
                                    onClick={() => {
                                      const d = new Date(lesson.createdAt).toLocaleDateString('ru-RU');
                                      setActiveCell({
                                        lessonId: lesson.id,
                                        studentId: student.id,
                                        studentName,
                                        dateStr: d,
                                        currentGrade: gradeValue || 4,
                                      });
                                      setGradeVal(gradeValue || 4);
                                    }}
                                    className={`w-9 h-7 rounded text-xs font-bold transition flex items-center justify-center mx-auto border ${
                                      gradeValue !== undefined
                                        ? gradeValue >= 3
                                          ? 'bg-emerald-50 text-emerald-800 border-emerald-200 hover:bg-emerald-100'
                                          : 'bg-red-50 text-red-800 border-red-200 hover:bg-red-100'
                                        : 'bg-transparent text-slate-300 border-dashed border-slate-200 hover:border-blue-400 hover:text-blue-600'
                                    }`}
                                    title="Нажмите, чтобы выставить или изменить оценку"
                                  >
                                    {gradeValue !== undefined ? gradeValue : '+'}
                                  </button>
                                ) : (
                                  <span
                                    className={`inline-block w-8 py-0.5 rounded text-xs font-bold border ${
                                      gradeValue !== undefined
                                        ? gradeValue >= 3
                                          ? 'bg-emerald-50 text-emerald-800 border-emerald-200'
                                          : 'bg-red-50 text-red-800 border-red-200'
                                        : 'text-slate-300 border-transparent'
                                    }`}
                                  >
                                    {gradeValue !== undefined ? gradeValue : '—'}
                                  </span>
                                )}
                              </td>
                            );
                          })
                        )}
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {}
      {showAddModal && (
        <div className="fixed inset-0 !mt-0 bg-black/40 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-lg p-5 w-full max-w-sm border border-slate-200 shadow-lg space-y-4">
            <h3 className="font-bold text-sm text-slate-900 flex items-center gap-2">
              <Calendar className="w-4 h-4 text-blue-600" />
              Новое занятие
            </h3>

            <p className="text-xs text-slate-500">
              Дисциплина: <strong className="text-slate-800">{selectedSubject?.name}</strong>
            </p>

            <form onSubmit={handleCreateLesson} className="space-y-3">
              <div>
                <label className="block text-xs font-medium text-slate-700 mb-1">
                  Дата и время проведения:
                </label>
                <input
                  type="datetime-local"
                  required
                  value={lessonDateTime}
                  onChange={(e) => setLessonDateTime(e.target.value)}
                  className="w-full border border-slate-300 rounded p-2 text-xs focus:outline-none focus:border-blue-500"
                />
              </div>

              <label className="flex items-start gap-2 text-xs text-slate-700 cursor-pointer pt-1">
                <input
                  type="checkbox"
                  checked={isDebtful}
                  onChange={(e) => setIsDebtful(e.target.checked)}
                  className="mt-0.5 rounded text-blue-600 focus:ring-0"
                />
                <span>Формировать задолженность (при оценке ниже 3 или её отсутствии)</span>
              </label>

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
                  disabled={savingLesson || !lessonDateTime}
                  className="px-3.5 py-1.5 text-xs bg-blue-600 hover:bg-blue-700 disabled:opacity-50 text-white font-medium rounded"
                >
                  {savingLesson ? 'Добавление...' : 'Создать занятие'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {}
      {activeCell && (
        <div className="fixed inset-0 !mt-0 bg-black/40 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-lg p-5 w-full max-w-xs border border-slate-200 shadow-lg space-y-3">
            <h3 className="font-bold text-sm text-slate-900">Выставить оценку</h3>

            <div className="text-xs text-slate-600 space-y-0.5">
              <div>Студент: <strong className="text-slate-800">{activeCell.studentName}</strong></div>
              <div>Дата занятия: <strong className="text-slate-800">{activeCell.dateStr}</strong></div>
            </div>

            <form onSubmit={handleSaveGrade} className="space-y-3 pt-1">
              <div className="grid grid-cols-4 gap-2">
                {[2, 3, 4, 5].map((val) => (
                  <button
                    key={val}
                    type="button"
                    onClick={() => setGradeVal(val)}
                    className={`py-2 text-sm font-bold rounded border transition ${
                      gradeVal === val
                        ? val >= 3
                          ? 'bg-emerald-600 text-white border-emerald-600'
                          : 'bg-red-600 text-white border-red-600'
                        : 'bg-white text-slate-700 border-slate-300 hover:bg-slate-50'
                    }`}
                  >
                    {val}
                  </button>
                ))}
              </div>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setActiveCell(null)}
                  className="px-3 py-1.5 text-xs text-slate-600 hover:bg-slate-100 rounded"
                >
                  Отмена
                </button>
                <button
                  type="submit"
                  disabled={savingGrade}
                  className="px-3 py-1.5 text-xs bg-blue-600 hover:bg-blue-700 disabled:opacity-50 text-white font-medium rounded"
                >
                  {savingGrade ? '...' : 'Сохранить'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
