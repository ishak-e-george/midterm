import React from 'react';
import { BrowserRouter as Router, Routes, Route, Link, useLocation } from 'react-router-dom';
import { LayoutDashboard, Calendar, Users, Plus, CheckCircle2, MoreVertical, Search, Bell } from 'lucide-react';
import TimetableGrid from './components/TimetableGrid';

const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'];
const FULL_DUMMY_ENTRIES = [];

// Priority-based subjects (Math, Science, English in first 4 periods)
const PRIORITY_SUBJECTS = [
  { name: 'Mathematics', teacher: 'DR. SMITH' },
  { name: 'Science', teacher: 'MR. WILSON' },
  { name: 'English', teacher: 'MS. BROWN' },
  { name: 'Physics', teacher: 'DR. KEVIN' },
];

const ELECTIVE_SUBJECTS = [
  { name: 'History', teacher: 'MS. DAVIS' },
  { name: 'Art', teacher: 'MRS. WHITE' },
  { name: 'Physical Ed', teacher: 'COACH J.' },
  { name: 'Chemistry', teacher: 'DR. ALICE' },
  { name: 'Biology', teacher: 'DR. SARAH' },
  { name: 'Geography', teacher: 'MR. GREEN' },
];

for (let p = 1; p <= 8; p++) {
  for (let d = 0; d < 5; d++) {
    const list = p <= 4 ? PRIORITY_SUBJECTS : ELECTIVE_SUBJECTS;
    const subIdx = (p + d) % list.length;
    
    FULL_DUMMY_ENTRIES.push({
      dayName: DAYS[d],
      periodNumber: p,
      subjectName: list[subIdx].name,
      teacherCode: list[subIdx].teacher
    });
  }
}

function Sidebar() {
  const location = useLocation();
  const isActive = (path) => location.pathname === path;

  return (
    <aside className="w-64 h-full bg-surface-primary border-r border-border-subtle p-6 flex flex-col gap-10">
      <div className="flex items-center gap-3">
        <div className="w-10 h-10 bg-accent-primary rounded-lg flex items-center justify-center text-white font-bold text-xl">A</div>
        <span className="text-foreground-primary text-xl font-bold tracking-tight">AstroTime</span>
      </div>
      
      <nav className="flex flex-col gap-1">
        <Link to="/" className={`nav-item ${isActive('/') ? 'nav-item-active' : 'nav-item-inactive'}`}>
          <LayoutDashboard size={20} className={isActive('/') ? 'text-accent-primary' : ''} />
          <span>Dashboard</span>
        </Link>
        <Link to="/timetable" className={`nav-item ${isActive('/timetable') ? 'nav-item-active' : 'nav-item-inactive'}`}>
          <Calendar size={20} className={isActive('/timetable') ? 'text-accent-primary' : ''} />
          <span>Timetables</span>
        </Link>
        <Link to="/teachers" className={`nav-item ${isActive('/teachers') ? 'nav-item-active' : 'nav-item-inactive'}`}>
          <Users size={20} className={isActive('/teachers') ? 'text-accent-primary' : ''} />
          <span>Teachers</span>
        </Link>
      </nav>

      <div className="mt-auto p-4 bg-surface-secondary rounded-lg border border-border-subtle">
        <div className="text-xs font-semibold text-foreground-secondary uppercase mb-2">Active Term</div>
        <div className="text-sm font-bold text-foreground-primary">Term 1, 2026/27</div>
      </div>
    </aside>
  );
}

function Dashboard() {
  return (
    <div className="flex flex-col gap-8">
      <header className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-foreground-primary">System Overview</h1>
          <p className="text-sm text-foreground-secondary mt-1">Global statistics and recent generation activity.</p>
        </div>
        <div className="flex gap-3">
          <div className="relative">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-foreground-secondary" size={16} />
            <input 
              type="text" 
              placeholder="Search timetables..." 
              className="pl-10 pr-4 py-2 bg-surface-primary border border-border-subtle rounded-sm text-sm focus:outline-none focus:border-accent-primary w-64"
            />
          </div>
          <button className="btn-primary">
            <Plus size={18} />
            <span>Generate New</span>
          </button>
        </div>
      </header>

      {/* Stats Grid */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <div className="card border border-border-subtle">
          <div className="flex justify-between items-start">
            <span className="text-sm font-medium text-foreground-secondary">Placed Lessons</span>
            <div className="p-2 bg-green-50 text-green-600 rounded-md">
              <CheckCircle2 size={16} />
            </div>
          </div>
          <div className="text-4xl font-bold text-foreground-primary mt-2">120/120</div>
          <div className="flex items-center gap-1 mt-4">
            <span className="text-xs font-bold text-green-600">100%</span>
            <span className="text-xs text-foreground-secondary">Completion rate</span>
          </div>
        </div>

        <div className="card border border-border-subtle">
          <div className="flex justify-between items-start">
            <span className="text-sm font-medium text-foreground-secondary">Hard Conflicts</span>
            <div className="p-2 bg-blue-50 text-blue-600 rounded-md">
              <CheckCircle2 size={16} />
            </div>
          </div>
          <div className="text-4xl font-bold text-foreground-primary mt-2">0</div>
          <div className="flex items-center gap-1 mt-4">
            <span className="text-xs font-bold text-blue-600">Stable</span>
            <span className="text-xs text-foreground-secondary">Production ready</span>
          </div>
        </div>

        <div className="card bg-accent-primary text-foreground-inverse">
          <span className="text-sm font-medium opacity-80">Active Timetable</span>
          <div className="text-3xl font-bold mt-2">v1.4 Final</div>
          <div className="flex items-center gap-2 mt-4 opacity-80">
            <div className="w-2 h-2 rounded-full bg-white animate-pulse" />
            <span className="text-xs font-medium">Published 2h ago</span>
          </div>
        </div>
      </div>

      {/* Recent Generations Table */}
      <section className="flex flex-col gap-4">
        <div className="flex justify-between items-end">
          <h2 className="text-xl font-bold text-foreground-primary">Recent Generations</h2>
          <Link to="/timetable" className="text-sm font-semibold text-accent-primary hover:underline">View All</Link>
        </div>
        <div className="table-container border border-border-subtle">
          <div className="table-header">
            <div className="flex-1 font-bold text-xs uppercase tracking-wider text-foreground-secondary">Name</div>
            <div className="w-40 font-bold text-xs uppercase tracking-wider text-foreground-secondary">Status</div>
            <div className="w-24 font-bold text-xs uppercase tracking-wider text-foreground-secondary text-right pr-4">Score</div>
            <div className="w-40 font-bold text-xs uppercase tracking-wider text-foreground-secondary">Date</div>
            <div className="w-10"></div>
          </div>
          
          {[
            { name: 'Term 1 Final v2', status: 'Published', statusColor: 'bg-green-500', score: 1000, date: '2h ago' },
            { name: 'Draft Test 14', status: 'Generated', statusColor: 'bg-foreground-secondary', score: 900, date: '4h ago' },
            { name: 'Nightly Run #402', status: 'Failed', statusColor: 'bg-red-500', score: 112, date: '1d ago' },
          ].map((row, i) => (
            <div key={i} className="table-row hover:bg-surface-secondary/50 transition-colors group">
              <div className="flex-1 text-sm text-foreground-primary font-semibold">{row.name}</div>
              <div className="w-40 flex items-center gap-2">
                <div className={`w-2 h-2 rounded-full ${row.statusColor}`} />
                <span className="text-sm font-medium">{row.status}</span>
              </div>
              <div className="w-24 text-sm font-mono text-right pr-4">{row.score}</div>
              <div className="w-40 text-sm text-foreground-secondary font-medium">{row.date}</div>
              <div className="w-10 opacity-0 group-hover:opacity-100 transition-opacity">
                <button className="p-1 hover:bg-surface-tertiary rounded-md">
                  <MoreVertical size={16} className="text-foreground-secondary" />
                </button>
              </div>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}

function TimetablePage() {
  return (
    <div className="flex flex-col gap-8">
      <header className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-foreground-primary">Timetable View</h1>
          <p className="text-sm text-foreground-secondary mt-1">Detailed schedule for sections and teachers.</p>
        </div>
        <div className="flex gap-2 bg-surface-primary p-1 rounded-lg border border-border-subtle">
          <button className="px-4 py-1.5 bg-accent-primary text-white text-sm font-bold rounded-md shadow-sm">Sections</button>
          <button className="px-4 py-1.5 text-foreground-secondary text-sm font-bold rounded-md hover:bg-surface-tertiary">Teachers</button>
        </div>
      </header>

      <TimetableGrid entries={FULL_DUMMY_ENTRIES} />
    </div>
  );
}

function App() {
  return (
    <Router>
      <div className="flex h-screen w-full overflow-hidden">
        <Sidebar />

        <div className="flex-1 flex flex-col min-w-0">
          {/* Top Bar */}
          <div className="h-16 border-b border-border-subtle bg-surface-primary px-10 flex items-center justify-between">
            <div className="text-sm font-medium text-foreground-secondary">Welcome back, Administrator</div>
            <div className="flex items-center gap-4">
              <button className="p-2 hover:bg-surface-secondary rounded-full relative">
                <Bell size={18} className="text-foreground-secondary" />
                <div className="absolute top-2 right-2 w-2 h-2 bg-accent-primary rounded-full border-2 border-surface-primary" />
              </button>
              <div className="w-8 h-8 rounded-full bg-surface-tertiary border border-border-subtle" />
            </div>
          </div>

          {/* Page Content */}
          <div className="flex-1 p-10 overflow-y-auto">
            <Routes>
              <Route path="/" element={<Dashboard />} />
              <Route path="/timetable" element={<TimetablePage />} />
              <Route path="*" element={<Dashboard />} />
            </Routes>
          </div>
        </div>
      </div>
    </Router>
  );
}

export default App;
