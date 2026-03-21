import { Navigate, Route, Routes } from "react-router-dom";
import { AppLayout } from "../shared/layout/AppLayout";
import { DocumentsPage } from "../features/documents/DocumentsPage";
import { PlaceholderPage } from "../shared/layout/PlaceholderPage";

export function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<Navigate to="/documents" replace />} />
        <Route path="/documents" element={<DocumentsPage />} />
        <Route path="/documents/:documentId" element={<DocumentsPage />} />
        <Route
          path="/chat"
          element={
            <PlaceholderPage
              title="Chat Comes Next"
              description="The first frontend slice is focused on document operations and detail inspection."
            />
          }
        />
        <Route
          path="/search"
          element={
            <PlaceholderPage
              title="Search Comes After Chat"
              description="Semantic retrieval inspection is fixed for the third frontend slice."
            />
          }
        />
        <Route
          path="/settings"
          element={
            <PlaceholderPage
              title="Settings Follow The Retrieval Flows"
              description="AI model and provider settings are part of the third frontend slice."
            />
          }
        />
      </Route>
    </Routes>
  );
}

