ALTER TABLE public.libros
ADD COLUMN IF NOT EXISTS activo boolean NOT NULL DEFAULT true;
