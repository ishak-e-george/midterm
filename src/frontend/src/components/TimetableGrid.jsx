import React from 'react';

const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'];
const PERIODS = [
  { id: 1, time: '08:00', label: 'Period 1' },
  { id: 2, time: '08:50', label: 'Period 2' },
  { id: 3, time: '09:40', label: 'Period 3' },
  { id: 4, time: '10:30', label: 'Period 4' },
  { id: 'break', time: '11:20', label: 'Break', isBreak: true },
  { id: 5, time: '11:50', label: 'Period 5' },
  { id: 6, time: '12:40', label: 'Period 6' },
  { id: 7, time: '13:30', label: 'Period 7' },
  { id: 8, time: '14:20', label: 'Period 8' },
];

const SUBJECT_STYLES = {
  'Mathematics': 'bg-indigo-100 text-indigo-700 border-indigo-200',
  'English': 'bg-pink-100 text-pink-700 border-pink-200',
  'Science': 'bg-green-100 text-green-700 border-green-200',
  'History': 'bg-amber-100 text-amber-700 border-amber-200',
  'Art': 'bg-purple-100 text-purple-700 border-purple-200',
  'Physical Ed': 'bg-blue-100 text-blue-700 border-blue-200',
  'Physics': 'bg-cyan-100 text-cyan-700 border-cyan-200',
  'Chemistry': 'bg-teal-100 text-teal-700 border-teal-200',
  'Biology': 'bg-lime-100 text-lime-700 border-lime-200',
  'Geography': 'bg-orange-100 text-orange-700 border-orange-200',
  'Break': 'bg-surface-tertiary text-foreground-secondary border-dashed border-border-subtle',
  'Default': 'bg-surface-tertiary text-foreground-secondary border-border-subtle',
};

function TimetableGrid({ entries = [], title = "Class 10-A Timetable" }) {
  // Organize entries by day and period
  const grid = {};
  entries.forEach(entry => {
    if (!grid[entry.periodNumber]) grid[entry.periodNumber] = {};
    grid[entry.periodNumber][entry.dayName] = entry;
  });

  return (
    <div className="flex flex-col gap-6 bg-surface-primary p-8 rounded-lg shadow-sm border border-border-subtle overflow-x-auto">
      <h2 className="text-2xl font-bold text-foreground-primary">{title}</h2>
      
      <div className="min-w-[800px]">
        {/* Header */}
        <div className="grid grid-cols-[100px_repeat(5,1fr)] gap-px bg-border-subtle border border-border-subtle rounded-t-lg overflow-hidden">
          <div className="bg-surface-tertiary p-3 text-xs font-semibold text-foreground-secondary uppercase tracking-wider">Time</div>
          {DAYS.map(day => (
            <div key={day} className="bg-surface-tertiary p-3 text-xs font-semibold text-foreground-secondary uppercase tracking-wider text-center">
              {day}
            </div>
          ))}
        </div>

        {/* Rows */}
        <div className="grid grid-cols-1 gap-px bg-border-subtle border-x border-b border-border-subtle rounded-b-lg overflow-hidden">
          {PERIODS.map(period => (
            <div key={period.id} className="grid grid-cols-[100px_repeat(5,1fr)] gap-px bg-border-subtle">
              {/* Time Cell */}
              <div className={`p-4 flex flex-col items-center justify-center gap-1 border-r border-border-subtle ${period.isBreak ? 'bg-surface-tertiary' : 'bg-surface-primary'}`}>
                <span className="text-sm font-bold text-foreground-primary">{period.time}</span>
                <span className="text-[10px] text-foreground-secondary uppercase font-medium">{period.label}</span>
              </div>

              {/* Day Cells */}
              {period.isBreak ? (
                <div className="col-span-5 bg-surface-tertiary p-4 flex items-center justify-center">
                  <div className="text-sm font-bold text-foreground-secondary uppercase tracking-[0.5em]">Lunch Break</div>
                </div>
              ) : (
                DAYS.map(day => {
                  const entry = grid[period.id]?.[day];
                  const style = entry ? (SUBJECT_STYLES[entry.subjectName] || SUBJECT_STYLES['Default']) : '';
                  
                  return (
                    <div key={day} className="bg-surface-primary p-2 min-h-[80px]">
                      {entry ? (
                        <div className={`h-full w-full p-3 rounded-md border ${style} flex flex-col justify-between transition-all hover:scale-[1.02] cursor-pointer shadow-sm`}>
                          <div className="font-bold text-sm leading-tight">{entry.subjectName}</div>
                          <div className="text-[11px] opacity-80 font-medium">
                            {entry.teacherCode || entry.sectionCode}
                          </div>
                        </div>
                      ) : (
                        <div className="h-full w-full rounded-md border border-dashed border-border-subtle opacity-20" />
                      )}
                    </div>
                  );
                })
              )}
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}

export default TimetableGrid;
