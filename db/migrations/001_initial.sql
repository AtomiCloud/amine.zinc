create extension if not exists pgcrypto;

create table if not exists folders (
  id uuid primary key,
  user_id text not null,
  name text not null,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  unique (user_id, name)
);

create table if not exists notes (
  id uuid primary key,
  user_id text not null,
  folder_id uuid not null references folders(id) on delete restrict,
  title text not null,
  raw_text text not null,
  title_source text not null check (title_source in ('user', 'llm', 'untitled')),
  title_approved boolean not null default false,
  breakdown_status text not null check (breakdown_status in ('not_started', 'running', 'done', 'failed')),
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now()
);

create index if not exists idx_notes_user_updated_at on notes(user_id, updated_at desc);
create index if not exists idx_notes_folder_id on notes(folder_id);

create table if not exists note_segments (
  id uuid primary key,
  note_id uuid not null references notes(id) on delete cascade,
  source text not null check (source in ('typed', 'voice', 'widget', 'merge')),
  text text not null,
  created_at timestamptz not null default now()
);

create index if not exists idx_note_segments_note_created_at on note_segments(note_id, created_at);

create table if not exists tasks (
  id uuid primary key,
  note_id uuid not null references notes(id) on delete cascade,
  local_order integer not null,
  title text not null,
  detail text not null,
  duration_minutes integer not null check (duration_minutes >= 15),
  suggested_start timestamptz not null,
  priority text not null check (priority in ('low', 'medium', 'high')),
  depends_on integer[] not null default '{}',
  accepted boolean not null default false,
  gcal_event_id text,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  unique (note_id, local_order)
);

create index if not exists idx_tasks_note_order on tasks(note_id, local_order);
create index if not exists idx_tasks_note_accepted on tasks(note_id, accepted);

create table if not exists google_tokens (
  user_id text primary key,
  encrypted_refresh_token text not null,
  access_token_hint text,
  expires_at timestamptz,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now()
);

create or replace function ensure_scratch_folder(p_user_id text)
returns uuid
language plpgsql
as $$
declare
  folder_id uuid;
begin
  select id into folder_id
  from folders
  where user_id = p_user_id and name = 'scratch';

  if folder_id is null then
    folder_id := gen_random_uuid();
    insert into folders (id, user_id, name)
    values (folder_id, p_user_id, 'scratch');
  end if;

  return folder_id;
end;
$$;
