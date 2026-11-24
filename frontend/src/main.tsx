import React from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import './styles.css';
import './employee-dashboard.css';
import './theme.css';
import './case-panel-theme.css';

createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>,
);
