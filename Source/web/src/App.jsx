import React, { useState } from 'react';
import { AuthProvider, useAuth } from './context/AuthContext';
import { LoginView } from './components/LoginView';
import { Navigation } from './components/Navigation';
import { DebtsTab } from './components/DebtsTab';
import { RetakesTab } from './components/RetakesTab';
import { SchedulesTab } from './components/SchedulesTab';
import { LessonsTab } from './components/LessonsTab';
import { SubjectsTab } from './components/SubjectsTab';
import { UsersTab } from './components/UsersTab';
import { SupportTab } from './components/SupportTab';

const MainApp = () => {
  const { user, loading } = useAuth();
  const [activeTab, setActiveTab] = useState('debts');

  if (loading) {
    return (
      <div className="min-h-screen bg-slate-50 flex items-center justify-center text-xs text-slate-500">
        Загрузка...
      </div>
    );
  }

  if (!user) {
    return <LoginView />;
  }

  return (
    <div className="min-h-screen bg-slate-50 flex flex-col text-slate-800">
      <Navigation activeTab={activeTab} setActiveTab={setActiveTab} />

      <main className="flex-1 flex flex-col max-w-6xl w-full mx-auto px-4 py-6">
        {activeTab === 'debts' && (
          <DebtsTab onNavigateToRetakes={() => setActiveTab('retakes')} />
        )}
        {activeTab === 'retakes' && <RetakesTab />}
        {activeTab === 'schedules' && <SchedulesTab />}
        {activeTab === 'lessons' && <LessonsTab />}
        {activeTab === 'subjects' && <SubjectsTab />}
        {activeTab === 'users' && <UsersTab />}
        {activeTab === 'support' && <SupportTab />}
      </main>
    </div>
  );
};

export default function App() {
  return (
    <AuthProvider>
      <MainApp />
    </AuthProvider>
  );
}
