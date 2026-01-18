import React from 'react';
import './App.css';

function App() {
  const handleDownload = async () => {
    try {
      const response = await fetch('http://localhost:5000/api/download?fileId=123');
      if (!response.ok) throw new Error('Download failed');
      const blob = await response.blob();
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'downloaded.pdf';
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
    } catch (error) {
      alert('Download failed: ' + error.message);
    }
  };

  return (
    <div className="App">
      <header className="App-header">
        <h1>POC Download File</h1>
        <button onClick={handleDownload}>Download PDF</button>
      </header>
    </div>
  );
}

export default App;